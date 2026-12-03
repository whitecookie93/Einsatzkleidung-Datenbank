using Dapper;

using Einsatzkleidung.Models;

namespace Einsatzkleidung.Data;


/// <summary>
/// Zugriff auf Stammdaten: Einheiten, Katalog (Kategorie, Artikeltyp, Größen) und Wartungspläne.
/// </summary>
public class StammdatenRepository(Database database)
{
    private const string LastIdSql = "SELECT last_insert_rowid();";

    // ---- Einheiten ----

    public async Task<IReadOnlyList<Einheit>> GetEinheitenAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<Einheit>(
            new CommandDefinition("SELECT Id, Name FROM Einheit ORDER BY Name", cancellationToken: cancellationToken))
            .ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<long> AddEinheitAsync(string name, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO Einheit (Name) VALUES (@name);" + LastIdSql,
            new { name = RequireText(name) },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    // ---- Kategorien ----

    public async Task<IReadOnlyList<Kategorie>> GetKategorienAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<Kategorie>(
            new CommandDefinition("SELECT Id, Name FROM Kategorie ORDER BY Name", cancellationToken: cancellationToken))
            .ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<long> AddKategorieAsync(string name, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO Kategorie (Name) VALUES (@name);" + LastIdSql,
            new { name = RequireText(name) },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    // ---- Artikeltypen ----

    public async Task<IReadOnlyList<Artikeltyp>> GetArtikeltypenAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<Artikeltyp>(new CommandDefinition(
            "SELECT Id, KategorieId, Bezeichnung FROM Artikeltyp ORDER BY Bezeichnung",
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<long> AddArtikeltypAsync(
        long kategorieId,
        string bezeichnung,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO Artikeltyp (KategorieId, Bezeichnung) VALUES (@kategorieId, @bezeichnung);" + LastIdSql,
            new { kategorieId, bezeichnung = RequireText(bezeichnung) },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    // ---- Größen ----

    public async Task<IReadOnlyList<Groesse>> GetGroessenAsync(
        long artikeltypId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<Groesse>(new CommandDefinition(
            "SELECT Id, ArtikeltypId, Wert, Sortierung FROM Groesse WHERE ArtikeltypId = @artikeltypId ORDER BY Sortierung, Wert",
            new { artikeltypId },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<long> AddGroesseAsync(
        long artikeltypId,
        string wert,
        int sortierung,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO Groesse (ArtikeltypId, Wert, Sortierung) VALUES (@artikeltypId, @wert, @sortierung);" + LastIdSql,
            new { artikeltypId, wert = RequireText(wert), sortierung },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    // ---- Wartungsarten und -pläne ----

    public async Task<IReadOnlyList<Wartungsart>> GetWartungsartenAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<Wartungsart>(
            new CommandDefinition("SELECT Id, Name FROM Wartungsart ORDER BY Name", cancellationToken: cancellationToken))
            .ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<long> AddWartungsartAsync(string name, CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO Wartungsart (Name) VALUES (@name);" + LastIdSql,
            new { name = RequireText(name) },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Wartungsplan>> GetWartungsplaeneAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<Wartungsplan>(new CommandDefinition(
            "SELECT Id, ArtikeltypId, WartungsartId, IntervallMonate FROM Wartungsplan",
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    /// <summary>
    /// Legt einen Wartungsplan an oder ersetzt das Intervall, falls für Typ und Art schon einer existiert.
    /// </summary>
    public async Task SetWartungsplanAsync(
        long artikeltypId,
        long wartungsartId,
        int intervallMonate,
        CancellationToken cancellationToken = default)
    {
        if (intervallMonate <= 0)
            throw new ArgumentOutOfRangeException(nameof(intervallMonate), "Intervall muss größer 0 sein.");

        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO Wartungsplan (ArtikeltypId, WartungsartId, IntervallMonate)
            VALUES (@artikeltypId, @wartungsartId, @intervallMonate)
            ON CONFLICT (ArtikeltypId, WartungsartId) DO UPDATE SET IntervallMonate = excluded.IntervallMonate
            """,
            new { artikeltypId, wartungsartId, intervallMonate },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    private static string RequireText(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Text darf nicht leer sein.", nameof(value));

        return value.Trim();
    }
}
