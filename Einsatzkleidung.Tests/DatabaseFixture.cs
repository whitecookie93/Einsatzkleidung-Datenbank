using Einsatzkleidung.Data;
using Einsatzkleidung.Models;

namespace Einsatzkleidung.Tests;


/// <summary>
/// Legt je Test eine frische SQLite-Datei mit etwas Beispieldaten an und räumt sie wieder weg.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly string _filePath = Path.Combine(Path.GetTempPath(), $"einsatzkleidung-{Guid.NewGuid():N}.db");

    public Database Database { get; private set; } = null!;

    public StammdatenRepository Stammdaten { get; private set; } = null!;

    public PersonRepository Personen { get; private set; } = null!;

    public ArtikelRepository Artikel { get; private set; } = null!;

    public long EinheitId { get; private set; }

    public long PersonId { get; private set; }

    public long JackeTypId { get; private set; }

    public long GroesseM { get; private set; }

    public long GroesseL { get; private set; }

    public long WaescheId { get; private set; }

    public async Task InitializeAsync()
    {
        Database = new Database(_filePath);
        await Database.InitializeAsync();

        Stammdaten = new StammdatenRepository(Database);
        Personen = new PersonRepository(Database);
        Artikel = new ArtikelRepository(Database);

        EinheitId = await Stammdaten.AddEinheitAsync("Einheit 1");
        var kategorieId = await Stammdaten.AddKategorieAsync("Schutzkleidung");
        JackeTypId = await Stammdaten.AddArtikeltypAsync(kategorieId, "Einsatzjacke");
        GroesseM = await Stammdaten.AddGroesseAsync(JackeTypId, "M", 1);
        GroesseL = await Stammdaten.AddGroesseAsync(JackeTypId, "L", 2);
        WaescheId = await Stammdaten.AddWartungsartAsync("Wäsche");
        PersonId = await Personen.AddPersonAsync(new Person { EinheitId = EinheitId, Name = "Max Muster" });
    }

    public Task DisposeAsync()
    {
        // Verbindungen sind nicht gepoolt, die Datei kann direkt gelöscht werden
        if (File.Exists(_filePath))
            File.Delete(_filePath);

        return Task.CompletedTask;
    }

    public Task<long> AddJackeAsync(string inventarnummer, Besitzmodus modus, long? groesseId = null, DateTime? angeschafft = null) =>
        Artikel.AddAsync(new Artikel
        {
            ArtikeltypId = JackeTypId,
            Inventarnummer = inventarnummer,
            Besitzmodus = modus,
            GroesseId = groesseId,
            Anschaffungsdatum = angeschafft ?? DateTime.Today,
        });
}
