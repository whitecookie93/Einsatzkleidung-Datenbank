using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzkleidung.Data;
using Einsatzkleidung.Localization;
using Einsatzkleidung.Models;
using Einsatzkleidung.Services;

namespace Einsatzkleidung.ViewModels;


/// <summary>
/// Artikelbestand: Liste, Anlegen, Ausgabe/Rückgabe, Aussondern und Wartung.
/// </summary>
public partial class ArtikelViewModel(
    ArtikelRepository artikel,
    StammdatenRepository stammdaten,
    PersonRepository personen,
    AusgabeService ausgabe,
    WartungService wartung) : ViewModelBase
{
    private bool _laedt;

    [ObservableProperty]
    private ArtikelAnsicht? _selectedArtikel;

    [ObservableProperty]
    private Auswahl? _filterEinheit;

    [ObservableProperty]
    private Auswahl? _filterTyp;

    // Neuer Artikel
    [ObservableProperty]
    private Artikeltyp? _neuTyp;

    [ObservableProperty]
    private string _neuInventarnummer = string.Empty;

    [ObservableProperty]
    private Groesse? _neuGroesse;

    [ObservableProperty]
    private Besitzmodus _neuModus = Besitzmodus.Personalisiert;

    // Aktionen auf dem gewählten Artikel
    [ObservableProperty]
    private Person? _selectedPerson;

    [ObservableProperty]
    private Wartungsart? _selectedWartungsart;

    // Vorschlag aus dem Pool
    [ObservableProperty]
    private Artikeltyp? _vorschlagTyp;

    [ObservableProperty]
    private ArtikelAnsicht? _selectedVorschlag;

    /// <summary>Freie Pool-Artikel, passende Größe der gewählten Person zuerst.</summary>
    public ObservableCollection<ArtikelAnsicht> Vorschlaege { get; } = [];

    public ObservableCollection<ArtikelAnsicht> Artikel { get; } = [];

    public ObservableCollection<Auswahl> FilterEinheiten { get; } = [];

    public ObservableCollection<Auswahl> FilterTypen { get; } = [];

    public ObservableCollection<Artikeltyp> Typen { get; } = [];

    public ObservableCollection<Groesse> NeuGroessen { get; } = [];

    public ObservableCollection<Person> Personen { get; } = [];

    public ObservableCollection<Wartungsart> Wartungsarten { get; } = [];

    public ObservableCollection<AusgabeAnsicht> Historie { get; } = [];

    public IReadOnlyList<Besitzmodus> Modi { get; } = Enum.GetValues<Besitzmodus>();

    partial void OnFilterEinheitChanged(Auswahl? value) => FilterGeaendert();

    partial void OnFilterTypChanged(Auswahl? value) => FilterGeaendert();

    partial void OnSelectedArtikelChanged(ArtikelAnsicht? value) => HistorieCommand.Execute(null);

    partial void OnNeuTypChanged(Artikeltyp? value) => NeuGroessenCommand.Execute(null);

    private void FilterGeaendert()
    {
        if (!_laedt)
            LadenCommand.Execute(null);
    }

    [RelayCommand]
    private Task LadenAsync() => AusfuehrenAsync(async () =>
    {
        _laedt = true;
        try
        {
            var vorherigerArtikel = SelectedArtikel?.Id;
            var einheitId = FilterEinheit?.Id;
            var typId = FilterTyp?.Id;

            var einheiten = await stammdaten.GetEinheitenAsync();
            var typen = await stammdaten.GetArtikeltypenAsync();
            var arten = await stammdaten.GetWartungsartenAsync();
            var alle = await personen.GetPersonenAsync();

            Fuellen(FilterEinheiten, MitAlle(einheiten.Select(e => new Auswahl(e.Id, e.Name))));
            Fuellen(FilterTypen, MitAlle(typen.Select(t => new Auswahl(t.Id, t.Bezeichnung))));
            Fuellen(Typen, typen);
            Fuellen(Wartungsarten, arten);
            Fuellen(Personen, alle);

            FilterEinheit = FilterEinheiten.FirstOrDefault(e => e.Id == einheitId) ?? FilterEinheiten[0];
            FilterTyp = FilterTypen.FirstOrDefault(t => t.Id == typId) ?? FilterTypen[0];

            var liste = await artikel.GetAnsichtAsync(typId, null, einheitId);
            Fuellen(Artikel, liste);
            SelectedArtikel = Artikel.FirstOrDefault(a => a.Id == vorherigerArtikel);
        }
        finally
        {
            _laedt = false;
        }
    });

    [RelayCommand]
    private Task NeuGroessenAsync() => AusfuehrenAsync(async () =>
    {
        NeuGroessen.Clear();
        NeuGroesse = null;
        if (NeuTyp is null)
            return;

        foreach (var groesse in await stammdaten.GetGroessenAsync(NeuTyp.Id))
            NeuGroessen.Add(groesse);
    });

    [RelayCommand]
    private Task HistorieAsync() => AusfuehrenAsync(async () =>
    {
        Historie.Clear();
        if (SelectedArtikel is null)
            return;

        foreach (var eintrag in await ausgabe.GetHistorieAsync(artikelId: SelectedArtikel.Id))
            Historie.Add(eintrag);
    });

    [RelayCommand]
    private Task AnlegenAsync() => AusfuehrenAsync(async () =>
    {
        if (NeuTyp is null)
            throw new InvalidOperationException(LocalizationManager.Get("Fehler_TypWaehlen"));

        await artikel.AddAsync(new Artikel
        {
            ArtikeltypId = NeuTyp.Id,
            Inventarnummer = NeuInventarnummer,
            GroesseId = NeuGroesse?.Id,
            Besitzmodus = NeuModus,
        });
        NeuInventarnummer = string.Empty;
        await LadenAsync();
    });

    [RelayCommand]
    private Task AusgebenAsync() => AusfuehrenAsync(async () =>
    {
        var gewaehlt = ArtikelGewaehlt();
        if (SelectedPerson is null)
            throw new InvalidOperationException(LocalizationManager.Get("Fehler_PersonWaehlen"));

        await ausgabe.AusgebenAsync(gewaehlt.Id, SelectedPerson.Id);
        await LadenAsync();
    });

    [RelayCommand]
    private Task VorschlaegeSuchenAsync() => AusfuehrenAsync(async () =>
    {
        if (SelectedPerson is null)
            throw new InvalidOperationException(LocalizationManager.Get("Fehler_PersonWaehlen"));
        if (VorschlagTyp is null)
            throw new InvalidOperationException(LocalizationManager.Get("Fehler_TypWaehlen"));

        Fuellen(Vorschlaege, await ausgabe.GetPassendePoolArtikelAsync(SelectedPerson.Id, VorschlagTyp.Id));
        if (Vorschlaege.Count == 0)
            Meldung = LocalizationManager.Get("Status_KeinVorschlag");
    });

    [RelayCommand]
    private Task VorschlagAusgebenAsync() => AusfuehrenAsync(async () =>
    {
        if (SelectedPerson is null)
            throw new InvalidOperationException(LocalizationManager.Get("Fehler_PersonWaehlen"));
        if (SelectedVorschlag is null)
            throw new InvalidOperationException(LocalizationManager.Get("Fehler_VorschlagWaehlen"));

        await ausgabe.AusgebenAsync(SelectedVorschlag.Id, SelectedPerson.Id);
        Vorschlaege.Clear();
        await LadenAsync();
    });

    [RelayCommand]
    private Task ZuruecknehmenAsync() => AusfuehrenAsync(async () =>
    {
        await ausgabe.ZuruecknehmenAsync(ArtikelGewaehlt().Id);
        await LadenAsync();
    });

    [RelayCommand]
    private Task AussondernAsync() => AusfuehrenAsync(async () =>
    {
        await artikel.SetZustandAsync(ArtikelGewaehlt().Id, Zustand.Ausgesondert);
        await LadenAsync();
    });

    [RelayCommand]
    private Task WartungStartenAsync() => AusfuehrenAsync(async () =>
    {
        var gewaehlt = ArtikelGewaehlt();
        if (SelectedWartungsart is null)
            throw new InvalidOperationException(LocalizationManager.Get("Fehler_WartungsartWaehlen"));

        await wartung.StartenAsync(gewaehlt.Id, SelectedWartungsart.Id);
        await LadenAsync();
    });

    [RelayCommand]
    private Task WartungAbschliessenAsync() => AusfuehrenAsync(async () =>
    {
        await wartung.AbschliessenAsync(ArtikelGewaehlt().Id);
        await LadenAsync();
    });

    private ArtikelAnsicht ArtikelGewaehlt() =>
        SelectedArtikel ?? throw new InvalidOperationException(LocalizationManager.Get("Fehler_ArtikelWaehlen"));

    private static void Fuellen<T>(ObservableCollection<T> ziel, IEnumerable<T> quelle)
    {
        ziel.Clear();
        foreach (var eintrag in quelle)
            ziel.Add(eintrag);
    }
}
