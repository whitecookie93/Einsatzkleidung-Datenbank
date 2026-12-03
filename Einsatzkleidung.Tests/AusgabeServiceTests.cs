using Einsatzkleidung.Models;
using Einsatzkleidung.Services;

namespace Einsatzkleidung.Tests;


public class AusgabeServiceTests : IAsyncLifetime
{
    private readonly DatabaseFixture _fx = new();
    private AusgabeService _ausgabe = null!;
    private WartungService _wartung = null!;

    public async Task InitializeAsync()
    {
        await _fx.InitializeAsync();
        _ausgabe = new AusgabeService(_fx.Database);
        _wartung = new WartungService(_fx.Database);
    }

    public Task DisposeAsync() => _fx.DisposeAsync();

    [Fact]
    public async Task Ausgeben_UndZuruecknehmen_FuehrtHistorie()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Personalisiert);

        await _ausgabe.AusgebenAsync(artikelId, _fx.PersonId);
        var offen = await _ausgabe.GetHistorieAsync(artikelId: artikelId);
        Assert.Single(offen);
        Assert.True(offen[0].IstOffen);

        await _ausgabe.ZuruecknehmenAsync(artikelId);
        var danach = await _ausgabe.GetHistorieAsync(artikelId: artikelId);
        Assert.Single(danach);
        Assert.False(danach[0].IstOffen);
    }

    [Fact]
    public async Task Ausgeben_BereitsAusgegeben_WirftException()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool);
        var zweitePerson = await _fx.Personen.AddPersonAsync(new Person { EinheitId = _fx.EinheitId, Name = "Erika" });
        await _ausgabe.AusgebenAsync(artikelId, _fx.PersonId);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _ausgabe.AusgebenAsync(artikelId, zweitePerson));
    }

    [Fact]
    public async Task Ausgeben_Ausgesondert_WirftException()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool);
        await _fx.Artikel.SetZustandAsync(artikelId, Zustand.Ausgesondert);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _ausgabe.AusgebenAsync(artikelId, _fx.PersonId));
    }

    [Fact]
    public async Task Ausgeben_InaktivePerson_WirftException()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool);
        await _fx.Personen.UpdatePersonAsync(new Person
        {
            Id = _fx.PersonId,
            EinheitId = _fx.EinheitId,
            Name = "Max Muster",
            Aktiv = false,
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => _ausgabe.AusgebenAsync(artikelId, _fx.PersonId));
    }

    [Fact]
    public async Task Ausgeben_InWartung_WirftException()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool);
        await _wartung.StartenAsync(artikelId, _fx.WaescheId);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _ausgabe.AusgebenAsync(artikelId, _fx.PersonId));
    }

    [Fact]
    public async Task Zuruecknehmen_NichtAusgegeben_WirftException()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Pool);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _ausgabe.ZuruecknehmenAsync(artikelId));
    }

    [Fact]
    public async Task Aussondern_BeendetOffeneAusgabe()
    {
        var artikelId = await _fx.AddJackeAsync("J-1", Besitzmodus.Personalisiert);
        await _ausgabe.AusgebenAsync(artikelId, _fx.PersonId);

        await _fx.Artikel.SetZustandAsync(artikelId, Zustand.Ausgesondert);

        var historie = await _ausgabe.GetHistorieAsync(artikelId: artikelId);
        Assert.False(historie[0].IstOffen);
    }

    [Fact]
    public async Task PassendePoolArtikel_HinterlegteGroesseKommtZuerst()
    {
        await _fx.Personen.SetGroesseAsync(_fx.PersonId, _fx.JackeTypId, _fx.GroesseL);
        await _fx.AddJackeAsync("J-M", Besitzmodus.Pool, _fx.GroesseM);
        await _fx.AddJackeAsync("J-L", Besitzmodus.Pool, _fx.GroesseL);
        await _fx.AddJackeAsync("J-Eigen", Besitzmodus.Personalisiert, _fx.GroesseL);

        var treffer = await _ausgabe.GetPassendePoolArtikelAsync(_fx.PersonId, _fx.JackeTypId);

        Assert.Equal(["J-L", "J-M"], treffer.Select(a => a.Inventarnummer));
    }

    [Fact]
    public async Task SetGroesse_FremdeGroesse_WirftException()
    {
        var kategorieId = (await _fx.Stammdaten.GetKategorienAsync())[0].Id;
        var helmId = await _fx.Stammdaten.AddArtikeltypAsync(kategorieId, "Helm");
        var helmGroesse = await _fx.Stammdaten.AddGroesseAsync(helmId, "58", 1);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _fx.Personen.SetGroesseAsync(_fx.PersonId, _fx.JackeTypId, helmGroesse));
    }
}
