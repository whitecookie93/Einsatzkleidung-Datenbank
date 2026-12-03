using Dapper;

using Einsatzkleidung.Models;

namespace Einsatzkleidung.Data;


/// <summary>
/// Zugriff auf Personen und deren Kleidergrößen.
/// </summary>
public class PersonRepository(Database database)
{
    /// <summary>
    /// Liefert Personen, optional gefiltert nach Einheit.
    /// </summary>
    public async Task<IReadOnlyList<Person>> GetPersonenAsync(
        long? einheitId = null,
        bool nurAktive = true,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<Person>(new CommandDefinition(
            """
            SELECT Id, EinheitId, Name, Personalnummer, Aktiv FROM Person
            WHERE (@einheitId IS NULL OR EinheitId = @einheitId) AND (@nurAktive = 0 OR Aktiv = 1)
            ORDER BY Name
            """,
            new { einheitId, nurAktive },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.AsList();
    }

    public async Task<long> AddPersonAsync(Person person, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (string.IsNullOrWhiteSpace(person.Name))
            throw new ArgumentException("Name fehlt.", nameof(person));

        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO Person (EinheitId, Name, Personalnummer, Aktiv)
            VALUES (@EinheitId, @Name, @Personalnummer, @Aktiv);
            SELECT last_insert_rowid();
            """,
            new { person.EinheitId, Name = person.Name.Trim(), person.Personalnummer, person.Aktiv },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task UpdatePersonAsync(Person person, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(person);

        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE Person SET EinheitId = @EinheitId, Name = @Name, Personalnummer = @Personalnummer, Aktiv = @Aktiv WHERE Id = @Id",
            person,
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    /// <summary>
    /// Liefert die Größe einer Person je Artikeltyp (Artikeltyp-Id → Größen-Id).
    /// </summary>
    public async Task<IReadOnlyDictionary<long, long>> GetGroessenAsync(
        long personId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<(long ArtikeltypId, long GroesseId)>(new CommandDefinition(
            "SELECT ArtikeltypId, GroesseId FROM PersonGroesse WHERE PersonId = @personId",
            new { personId },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.ToDictionary(row => row.ArtikeltypId, row => row.GroesseId);
    }

    /// <summary>
    /// Setzt oder ersetzt die Größe einer Person für einen Artikeltyp.
    /// </summary>
    public async Task SetGroesseAsync(
        long personId,
        long artikeltypId,
        long groesseId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);

        // Größe muss zur Werteliste des Artikeltyps gehören
        var passt = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "SELECT COUNT(*) FROM Groesse WHERE Id = @groesseId AND ArtikeltypId = @artikeltypId",
            new { groesseId, artikeltypId },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        if (passt == 0)
            throw new InvalidOperationException("Die Größe gehört nicht zu diesem Artikeltyp.");

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO PersonGroesse (PersonId, ArtikeltypId, GroesseId) VALUES (@personId, @artikeltypId, @groesseId)
            ON CONFLICT (PersonId, ArtikeltypId) DO UPDATE SET GroesseId = excluded.GroesseId
            """,
            new { personId, artikeltypId, groesseId },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }
}
