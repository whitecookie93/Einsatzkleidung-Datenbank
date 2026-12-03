using Dapper;

using Einsatzkleidung.Models;

namespace Einsatzkleidung.Data;


/// <summary>
/// Zugriff auf den Artikelbestand.
/// </summary>
public class ArtikelRepository(Database database)
{
    private const string ListSql = """
        SELECT a.Id, a.Inventarnummer, a.ArtikeltypId, t.Bezeichnung AS Artikeltyp, g.Wert AS Groesse,
               a.Besitzmodus, a.Zustand,
               p.Id AS PersonId, p.Name AS Person, e.Id AS EinheitId, e.Name AS Einheit,
               EXISTS (SELECT 1 FROM Wartung w WHERE w.ArtikelId = a.Id AND w.Ende IS NULL) AS InWartung
        FROM Artikel a
        JOIN Artikeltyp t ON t.Id = a.ArtikeltypId
        LEFT JOIN Groesse g ON g.Id = a.GroesseId
        LEFT JOIN Ausgabe ag ON ag.ArtikelId = a.Id AND ag.Bis IS NULL
        LEFT JOIN Person p ON p.Id = ag.PersonId
        LEFT JOIN Einheit e ON e.Id = p.EinheitId
        WHERE (@artikeltypId IS NULL OR a.ArtikeltypId = @artikeltypId)
          AND (@besitzmodus IS NULL OR a.Besitzmodus = @besitzmodus)
          AND (@einheitId IS NULL OR e.Id = @einheitId)
          AND (@inklusiveAusgesondert = 1 OR a.Zustand <> @ausgesondert)
        ORDER BY t.Bezeichnung, a.Inventarnummer
        """;

    /// <summary>
    /// Liefert die Artikelliste mit optionalen Filtern.
    /// </summary>
    public async Task<IReadOnlyList<ArtikelAnsicht>> GetAnsichtAsync(
        long? artikeltypId = null,
        Besitzmodus? besitzmodus = null,
        long? einheitId = null,
        bool inklusiveAusgesondert = false,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<ArtikelAnsicht>(new CommandDefinition(
            ListSql,
            new
            {
                artikeltypId,
                besitzmodus = besitzmodus.HasValue ? (int?)besitzmodus.Value : null,
                einheitId,
                inklusiveAusgesondert,
                ausgesondert = (int)Zustand.Ausgesondert,
            },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<Artikel?> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await connection.QuerySingleOrDefaultAsync<Artikel>(new CommandDefinition(
            """
            SELECT Id, ArtikeltypId, Inventarnummer, GroesseId, Besitzmodus, Zustand, Anschaffungsdatum
            FROM Artikel WHERE Id = @id
            """,
            new { id },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<long> AddAsync(Artikel artikel, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(artikel);
        if (string.IsNullOrWhiteSpace(artikel.Inventarnummer))
            throw new ArgumentException("Inventarnummer fehlt.", nameof(artikel));

        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);

        if (artikel.GroesseId is { } groesseId)
            await EnsureGroesseGehoertZuTypAsync(connection, groesseId, artikel.ArtikeltypId, cancellationToken)
                .ConfigureAwait(false);

        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO Artikel (ArtikeltypId, Inventarnummer, GroesseId, Besitzmodus, Zustand, Anschaffungsdatum)
            VALUES (@ArtikeltypId, @Inventarnummer, @GroesseId, @Besitzmodus, @Zustand, @Anschaffungsdatum);
            SELECT last_insert_rowid();
            """,
            new
            {
                artikel.ArtikeltypId,
                Inventarnummer = artikel.Inventarnummer.Trim(),
                artikel.GroesseId,
                Besitzmodus = (int)artikel.Besitzmodus,
                Zustand = (int)artikel.Zustand,
                artikel.Anschaffungsdatum,
            },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    /// <summary>
    /// Ändert den Zustand eines Artikels. Aussondern beendet zusätzlich eine offene Ausgabe.
    /// </summary>
    public async Task SetZustandAsync(long artikelId, Zustand zustand, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE Artikel SET Zustand = @zustand WHERE Id = @artikelId",
            new { artikelId, zustand = (int)zustand },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        if (zustand == Zustand.Ausgesondert)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE Ausgabe SET Bis = @heute WHERE ArtikelId = @artikelId AND Bis IS NULL",
                new { artikelId, heute = DateTime.Today },
                transaction,
                cancellationToken: cancellationToken)).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task EnsureGroesseGehoertZuTypAsync(
        Microsoft.Data.Sqlite.SqliteConnection connection,
        long groesseId,
        long artikeltypId,
        CancellationToken cancellationToken)
    {
        var passt = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "SELECT COUNT(*) FROM Groesse WHERE Id = @groesseId AND ArtikeltypId = @artikeltypId",
            new { groesseId, artikeltypId },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (passt == 0)
            throw new InvalidOperationException("Die Größe gehört nicht zu diesem Artikeltyp.");
    }
}
