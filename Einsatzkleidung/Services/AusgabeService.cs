using Dapper;

using Einsatzkleidung.Data;
using Einsatzkleidung.Models;

namespace Einsatzkleidung.Services;


/// <summary>
/// Ausgabe und Rücknahme von Artikeln inklusive der Geschäftsregeln.
/// </summary>
public class AusgabeService(Database database)
{
    private const string HistorieSql = """
        SELECT ag.Id, ag.ArtikelId, a.Inventarnummer, t.Bezeichnung AS Artikeltyp,
               p.Id AS PersonId, p.Name AS Person, e.Name AS Einheit, ag.Von, ag.Bis
        FROM Ausgabe ag
        JOIN Artikel a ON a.Id = ag.ArtikelId
        JOIN Artikeltyp t ON t.Id = a.ArtikeltypId
        JOIN Person p ON p.Id = ag.PersonId
        JOIN Einheit e ON e.Id = p.EinheitId
        WHERE (@artikelId IS NULL OR ag.ArtikelId = @artikelId)
          AND (@personId IS NULL OR ag.PersonId = @personId)
        ORDER BY ag.Von DESC, ag.Id DESC
        """;

    /// <summary>
    /// Gibt einen Artikel an eine Person aus.
    /// </summary>
    /// <exception cref="InvalidOperationException">Wenn eine Geschäftsregel verletzt wird.</exception>
    public async Task<long> AusgebenAsync(
        long artikelId,
        long personId,
        DateTime? von = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var zustand = await connection.QuerySingleOrDefaultAsync<int?>(new CommandDefinition(
            "SELECT Zustand FROM Artikel WHERE Id = @artikelId",
            new { artikelId },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (zustand is null)
            throw new InvalidOperationException("Der Artikel existiert nicht.");
        if (zustand == (int)Zustand.Ausgesondert)
            throw new InvalidOperationException("Ein ausgesonderter Artikel kann nicht ausgegeben werden.");

        var personAktiv = await connection.QuerySingleOrDefaultAsync<bool?>(new CommandDefinition(
            "SELECT Aktiv FROM Person WHERE Id = @personId",
            new { personId },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (personAktiv is null)
            throw new InvalidOperationException("Die Person existiert nicht.");
        if (personAktiv == false)
            throw new InvalidOperationException("An eine inaktive Person kann nichts ausgegeben werden.");

        var inWartung = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "SELECT COUNT(*) FROM Wartung WHERE ArtikelId = @artikelId AND Ende IS NULL",
            new { artikelId },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (inWartung > 0)
            throw new InvalidOperationException("Der Artikel ist in der Wartung und kann nicht ausgegeben werden.");

        var offen = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "SELECT COUNT(*) FROM Ausgabe WHERE ArtikelId = @artikelId AND Bis IS NULL",
            new { artikelId },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (offen > 0)
            throw new InvalidOperationException("Der Artikel ist bereits ausgegeben.");

        var id = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO Ausgabe (ArtikelId, PersonId, Von) VALUES (@artikelId, @personId, @von); SELECT last_insert_rowid();",
            new { artikelId, personId, von = (von ?? DateTime.Today).Date },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return id;
    }

    /// <summary>
    /// Nimmt einen ausgegebenen Artikel zurück.
    /// </summary>
    /// <exception cref="InvalidOperationException">Wenn der Artikel nicht ausgegeben ist.</exception>
    public async Task ZuruecknehmenAsync(
        long artikelId,
        DateTime? bis = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);

        var geaendert = await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE Ausgabe SET Bis = @bis WHERE ArtikelId = @artikelId AND Bis IS NULL",
            new { artikelId, bis = (bis ?? DateTime.Today).Date },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (geaendert == 0)
            throw new InvalidOperationException("Der Artikel ist nicht ausgegeben.");
    }

    /// <summary>
    /// Liefert die Ausgabe-Historie, optional für einen Artikel oder eine Person.
    /// </summary>
    public async Task<IReadOnlyList<AusgabeAnsicht>> GetHistorieAsync(
        long? artikelId = null,
        long? personId = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<AusgabeAnsicht>(new CommandDefinition(
            HistorieSql,
            new { artikelId, personId },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    /// <summary>
    /// Liefert freie Pool-Artikel eines Typs. Mit Größenvorschlag der Person zuerst.
    /// </summary>
    /// <param name="personId">Person, deren hinterlegte Größe bevorzugt wird.</param>
    /// <param name="artikeltypId">Gesuchter Artikeltyp.</param>
    public async Task<IReadOnlyList<ArtikelAnsicht>> GetPassendePoolArtikelAsync(
        long personId,
        long artikeltypId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<ArtikelAnsicht>(new CommandDefinition(
            """
            SELECT a.Id, a.Inventarnummer, a.ArtikeltypId, t.Bezeichnung AS Artikeltyp, g.Wert AS Groesse,
                   a.Besitzmodus, a.Zustand
            FROM Artikel a
            JOIN Artikeltyp t ON t.Id = a.ArtikeltypId
            LEFT JOIN Groesse g ON g.Id = a.GroesseId
            LEFT JOIN PersonGroesse pg ON pg.PersonId = @personId AND pg.ArtikeltypId = a.ArtikeltypId
            WHERE a.ArtikeltypId = @artikeltypId
              AND a.Besitzmodus = @pool
              AND a.Zustand NOT IN (@defekt, @ausgesondert)
              AND NOT EXISTS (SELECT 1 FROM Ausgabe ag WHERE ag.ArtikelId = a.Id AND ag.Bis IS NULL)
              AND NOT EXISTS (SELECT 1 FROM Wartung w WHERE w.ArtikelId = a.Id AND w.Ende IS NULL)
            ORDER BY (a.GroesseId IS NOT NULL AND a.GroesseId = pg.GroesseId) DESC, a.Inventarnummer
            """,
            new
            {
                personId,
                artikeltypId,
                pool = (int)Besitzmodus.Pool,
                defekt = (int)Zustand.Defekt,
                ausgesondert = (int)Zustand.Ausgesondert,
            },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }
}
