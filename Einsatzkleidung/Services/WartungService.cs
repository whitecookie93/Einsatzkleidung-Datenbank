using Dapper;

using Einsatzkleidung.Data;
using Einsatzkleidung.Models;

namespace Einsatzkleidung.Services;


/// <summary>
/// Erfasst Wartungen (z. B. Wäsche) und berechnet Fälligkeiten aus den Wartungsplänen.
/// </summary>
public class WartungService(Database database)
{
    /// <summary>
    /// Schickt einen Artikel in die Wartung. Eine offene Ausgabe wird dabei beendet.
    /// </summary>
    /// <exception cref="InvalidOperationException">Wenn der Artikel schon in Wartung oder ausgesondert ist.</exception>
    public async Task<long> StartenAsync(
        long artikelId,
        long wartungsartId,
        string notiz = "",
        DateTime? beginn = null,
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
            throw new InvalidOperationException("Ein ausgesonderter Artikel kann nicht gewartet werden.");

        var offen = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "SELECT COUNT(*) FROM Wartung WHERE ArtikelId = @artikelId AND Ende IS NULL",
            new { artikelId },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (offen > 0)
            throw new InvalidOperationException("Der Artikel ist bereits in der Wartung.");

        var start = (beginn ?? DateTime.Today).Date;

        // Der Artikel verlässt den Träger, solange er in der Wäsche/Wartung ist
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE Ausgabe SET Bis = @start WHERE ArtikelId = @artikelId AND Bis IS NULL",
            new { artikelId, start },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        var id = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO Wartung (ArtikelId, WartungsartId, Beginn, Notiz)
            VALUES (@artikelId, @wartungsartId, @start, @notiz);
            SELECT last_insert_rowid();
            """,
            new { artikelId, wartungsartId, start, notiz = notiz ?? string.Empty },
            transaction,
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return id;
    }

    /// <summary>
    /// Schließt die offene Wartung eines Artikels ab. Das nächste Fälligkeitsdatum ergibt sich daraus automatisch.
    /// </summary>
    /// <exception cref="InvalidOperationException">Wenn der Artikel nicht in Wartung ist.</exception>
    public async Task AbschliessenAsync(
        long artikelId,
        DateTime? ende = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);

        var geaendert = await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE Wartung SET Ende = @ende WHERE ArtikelId = @artikelId AND Ende IS NULL",
            new { artikelId, ende = (ende ?? DateTime.Today).Date },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (geaendert == 0)
            throw new InvalidOperationException("Der Artikel ist nicht in der Wartung.");
    }

    /// <summary>
    /// Liefert die Wartungshistorie eines Artikels, neueste zuerst.
    /// </summary>
    public async Task<IReadOnlyList<Wartung>> GetHistorieAsync(
        long artikelId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<Wartung>(new CommandDefinition(
            """
            SELECT Id, ArtikelId, WartungsartId, Beginn, Ende, Notiz FROM Wartung
            WHERE ArtikelId = @artikelId ORDER BY Beginn DESC, Id DESC
            """,
            new { artikelId },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    /// <summary>
    /// Berechnet alle Fälligkeiten aus Wartungsplänen und bisherigen Wartungen.
    /// </summary>
    /// <param name="heute">Stichtag; Standard ist das heutige Datum.</param>
    /// <param name="einheitId">Nur Artikel, die aktuell Personen dieser Einheit zugeordnet sind.</param>
    /// <param name="nurHandlungsbedarf">Nur "bald fällig" und "überfällig" liefern.</param>
    public async Task<IReadOnlyList<FaelligkeitsEintrag>> GetFaelligkeitenAsync(
        DateTime? heute = null,
        long? einheitId = null,
        bool nurHandlungsbedarf = true,
        CancellationToken cancellationToken = default)
    {
        var stichtag = (heute ?? DateTime.Today).Date;

        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<FaelligkeitsZeile>(new CommandDefinition(
            """
            SELECT a.Id AS ArtikelId, a.Inventarnummer, t.Bezeichnung AS Artikeltyp,
                   wa.Id AS WartungsartId, wa.Name AS Wartungsart,
                   a.Anschaffungsdatum, wp.IntervallMonate,
                   (SELECT MAX(w.Ende) FROM Wartung w
                     WHERE w.ArtikelId = a.Id AND w.WartungsartId = wa.Id AND w.Ende IS NOT NULL) AS LetzteWartungEnde,
                   e.Id AS EinheitId, e.Name AS Einheit, p.Name AS Person
            FROM Artikel a
            JOIN Artikeltyp t ON t.Id = a.ArtikeltypId
            JOIN Wartungsplan wp ON wp.ArtikeltypId = a.ArtikeltypId
            JOIN Wartungsart wa ON wa.Id = wp.WartungsartId
            LEFT JOIN Ausgabe ag ON ag.ArtikelId = a.Id AND ag.Bis IS NULL
            LEFT JOIN Person p ON p.Id = ag.PersonId
            LEFT JOIN Einheit e ON e.Id = p.EinheitId
            WHERE a.Zustand <> @ausgesondert
              AND (@einheitId IS NULL OR e.Id = @einheitId)
              AND NOT EXISTS (SELECT 1 FROM Wartung o WHERE o.ArtikelId = a.Id AND o.Ende IS NULL)
            """,
            new { ausgesondert = (int)Zustand.Ausgesondert, einheitId },
            cancellationToken: cancellationToken)).ConfigureAwait(false);

        return rows
            .Select(row =>
            {
                var faelligAm = WartungsRechner.BerechneFaelligAm(
                    row.LetzteWartungEnde, row.Anschaffungsdatum, row.IntervallMonate);
                return new FaelligkeitsEintrag(
                    row.ArtikelId,
                    row.Inventarnummer,
                    row.Artikeltyp,
                    row.WartungsartId,
                    row.Wartungsart,
                    faelligAm,
                    WartungsRechner.BestimmeStatus(faelligAm, stichtag),
                    row.EinheitId,
                    row.Einheit,
                    row.Person);
            })
            .Where(eintrag => !nurHandlungsbedarf || eintrag.Status != FaelligkeitsStatus.Ok)
            .OrderBy(eintrag => eintrag.FaelligAm)
            .ThenBy(eintrag => eintrag.Inventarnummer)
            .ToList();
    }

    private sealed class FaelligkeitsZeile
    {
        public long ArtikelId { get; set; }

        public string Inventarnummer { get; set; } = string.Empty;

        public string Artikeltyp { get; set; } = string.Empty;

        public long WartungsartId { get; set; }

        public string Wartungsart { get; set; } = string.Empty;

        public DateTime Anschaffungsdatum { get; set; }

        public int IntervallMonate { get; set; }

        public DateTime? LetzteWartungEnde { get; set; }

        public long? EinheitId { get; set; }

        public string? Einheit { get; set; }

        public string? Person { get; set; }
    }
}
