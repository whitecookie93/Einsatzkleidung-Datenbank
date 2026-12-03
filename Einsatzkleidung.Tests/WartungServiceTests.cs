using Einsatzkleidung.Models;
using Einsatzkleidung.Services;

namespace Einsatzkleidung.Tests;


public class WartungServiceTests : IAsyncLifetime
{
    private static readonly DateTime Heute = new(2026, 6, 15);

    private readonly DatabaseFixture _fx = new();
    private AusgabeService _ausgabe = null!;
    private WartungService _wartung = null!;

    public async Task InitializeAsync()
    {
        await _fx.InitializeAsync();
        _ausgabe = new AusgabeService(_fx.Database);
        _wartung = new WartungService(_fx.Database);

        // Jacke: Wäsche alle 6 Monate
        await _fx.Stammdaten.SetWartungsplanAsync(_fx.JackeTypId, _fx.WaescheId, 6);
    }

    public Task DisposeAsync() => _fx.DisposeAsync();

    [Fact]
    public async Task Faelligkeit_NeuerArtikelOhneWartung_NutztAnschaffung()
    {
        await _fx.AddJackeAsync("J-1", Besitzmodus.Pool, angeschafft: new DateTime(2025, 12, 1));

        var eintraege = await _wartung.GetFaelligkeitenAsync(Heute, nurHandlungsbedarf: false);

        var eintrag = Assert.Single(eintraege);
        Assert.Equal(new DateTime(2026, 6, 1), eintrag.FaelligAm);
        Assert.Equal(FaelligkeitsStatus.Ueberfaellig, eintrag.Status);
    }

    [Fact]
    public async Task Abschliessen_SetztNaechsteFaelligkeitNeu()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool, angeschafft: new DateTime(2025, 1, 1));
        await _wartung.StartenAsync(artikelId, _fx.WaescheId, "Wäsche", beginn: new DateTime(2026, 6, 10));
        await _wartung.AbschliessenAsync(artikelId, new DateTime(2026, 6, 12));

        var eintraege = await _wartung.GetFaelligkeitenAsync(Heute, nurHandlungsbedarf: false);

        var eintrag = Assert.Single(eintraege);
        Assert.Equal(new DateTime(2026, 12, 12), eintrag.FaelligAm);
        Assert.Equal(FaelligkeitsStatus.Ok, eintrag.Status);
    }

    [Fact]
    public async Task Faelligkeit_ArtikelInWartung_WirdNichtAlsFaelligGemeldet()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool, angeschafft: new DateTime(2024, 1, 1));
        await _wartung.StartenAsync(artikelId, _fx.WaescheId, beginn: new DateTime(2026, 6, 14));

        var eintraege = await _wartung.GetFaelligkeitenAsync(Heute);

        Assert.Empty(eintraege);
    }

    [Fact]
    public async Task Faelligkeit_AusgesonderterArtikel_WirdIgnoriert()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool, angeschafft: new DateTime(2024, 1, 1));
        await _fx.Artikel.SetZustandAsync(artikelId, Zustand.Ausgesondert);

        var eintraege = await _wartung.GetFaelligkeitenAsync(Heute);

        Assert.Empty(eintraege);
    }

    [Fact]
    public async Task Faelligkeit_FilterNachEinheit()
    {
        var andereEinheit = await _fx.Stammdaten.AddEinheitAsync("Einheit 2");
        var anderePerson = await _fx.Personen.AddPersonAsync(new Person { EinheitId = andereEinheit, Name = "Erika" });
        var eigene = await _fx.AddJackeAsync("J-1", Besitzmodus.Personalisiert, angeschafft: new DateTime(2024, 1, 1));
        var fremde = await _fx.AddJackeAsync("J-2", Besitzmodus.Personalisiert, angeschafft: new DateTime(2024, 1, 1));
        await _ausgabe.AusgebenAsync(eigene, _fx.PersonId);
        await _ausgabe.AusgebenAsync(fremde, anderePerson);

        var eintraege = await _wartung.GetFaelligkeitenAsync(Heute, einheitId: _fx.EinheitId);

        var eintrag = Assert.Single(eintraege);
        Assert.Equal("J-1", eintrag.Inventarnummer);
        Assert.Equal("Max Muster", eintrag.Person);
    }

    [Fact]
    public async Task Starten_BeendetOffeneAusgabe()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Personalisiert);
        await _ausgabe.AusgebenAsync(artikelId, _fx.PersonId);

        await _wartung.StartenAsync(artikelId, _fx.WaescheId);

        var historie = await _ausgabe.GetHistorieAsync(artikelId: artikelId);
        Assert.False(historie[0].IstOffen);
    }

    [Fact]
    public async Task Starten_DoppeltOffen_WirftException()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool);
        await _wartung.StartenAsync(artikelId, _fx.WaescheId);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _wartung.StartenAsync(artikelId, _fx.WaescheId));
    }

    [Fact]
    public async Task Abschliessen_OhneOffeneWartung_WirftException()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _wartung.AbschliessenAsync(artikelId));
    }
}
