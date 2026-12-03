using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzkleidung.Data;
using Einsatzkleidung.Localization;
using Einsatzkleidung.Models;

namespace Einsatzkleidung.ViewModels;


/// <summary>
/// Pflege der Stammdaten: Einheiten, Katalog, Größenlisten, Wartungsarten und Wartungspläne.
/// </summary>
public partial class StammdatenViewModel(StammdatenRepository stammdaten) : ViewModelBase
{
    [ObservableProperty]
    private string _neueEinheit = string.Empty;

    [ObservableProperty]
    private string _neueKategorie = string.Empty;

    [ObservableProperty]
    private Kategorie? _selectedKategorie;

    [ObservableProperty]
    private string _neuerTyp = string.Empty;

    [ObservableProperty]
    private Artikeltyp? _selectedTyp;

    [ObservableProperty]
    private string _neueGroesse = string.Empty;

    [ObservableProperty]
    private string _neueWartungsart = string.Empty;

    [ObservableProperty]
    private Wartungsart? _selectedWartungsart;

    [ObservableProperty]
    private int _intervallMonate = 6;

    public ObservableCollection<Einheit> Einheiten { get; } = [];

    public ObservableCollection<Kategorie> Kategorien { get; } = [];

    public ObservableCollection<Artikeltyp> Typen { get; } = [];

    public ObservableCollection<Groesse> Groessen { get; } = [];

    public ObservableCollection<Wartungsart> Wartungsarten { get; } = [];

    public ObservableCollection<PlanZeile> Plaene { get; } = [];

    partial void OnSelectedTypChanged(Artikeltyp? value) => GroessenLadenCommand.Execute(null);

    [RelayCommand]
    private Task LadenAsync() => AusfuehrenAsync(async () =>
    {
        Fuellen(Einheiten, await stammdaten.GetEinheitenAsync());
        Fuellen(Kategorien, await stammdaten.GetKategorienAsync());
        Fuellen(Wartungsarten, await stammdaten.GetWartungsartenAsync());

        var typen = await stammdaten.GetArtikeltypenAsync();
        Fuellen(Typen, typen);

        var arten = Wartungsarten.ToDictionary(a => a.Id, a => a.Name);
        var bezeichnungen = typen.ToDictionary(t => t.Id, t => t.Bezeichnung);
        Fuellen(
            Plaene,
            (await stammdaten.GetWartungsplaeneAsync()).Select(p => new PlanZeile(
                bezeichnungen.GetValueOrDefault(p.ArtikeltypId, "?"),
                arten.GetValueOrDefault(p.WartungsartId, "?"),
                p.IntervallMonate)));
    });

    [RelayCommand]
    private Task GroessenLadenAsync() => AusfuehrenAsync(async () =>
    {
        Groessen.Clear();
        if (SelectedTyp is null)
            return;

        Fuellen(Groessen, await stammdaten.GetGroessenAsync(SelectedTyp.Id));
    });

    [RelayCommand]
    private Task EinheitAnlegenAsync() => AusfuehrenAsync(async () =>
    {
        await stammdaten.AddEinheitAsync(NeueEinheit);
        NeueEinheit = string.Empty;
        await LadenAsync();
    });

    [RelayCommand]
    private Task KategorieAnlegenAsync() => AusfuehrenAsync(async () =>
    {
        await stammdaten.AddKategorieAsync(NeueKategorie);
        NeueKategorie = string.Empty;
        await LadenAsync();
    });

    [RelayCommand]
    private Task TypAnlegenAsync() => AusfuehrenAsync(async () =>
    {
        var kategorie = SelectedKategorie ?? throw new InvalidOperationException(LocalizationManager.Get("Fehler_KategorieWaehlen"));

        await stammdaten.AddArtikeltypAsync(kategorie.Id, NeuerTyp);
        NeuerTyp = string.Empty;
        await LadenAsync();
    });

    [RelayCommand]
    private Task GroesseAnlegenAsync() => AusfuehrenAsync(async () =>
    {
        var typ = SelectedTyp ?? throw new InvalidOperationException(LocalizationManager.Get("Fehler_TypWaehlen"));

        // Neue Größe kommt ans Ende der Liste
        await stammdaten.AddGroesseAsync(typ.Id, NeueGroesse, Groessen.Count + 1);
        NeueGroesse = string.Empty;
        await GroessenLadenAsync();
    });

    [RelayCommand]
    private Task WartungsartAnlegenAsync() => AusfuehrenAsync(async () =>
    {
        await stammdaten.AddWartungsartAsync(NeueWartungsart);
        NeueWartungsart = string.Empty;
        await LadenAsync();
    });

    [RelayCommand]
    private Task PlanSetzenAsync() => AusfuehrenAsync(async () =>
    {
        var typ = SelectedTyp ?? throw new InvalidOperationException(LocalizationManager.Get("Fehler_TypWaehlen"));
        var art = SelectedWartungsart ?? throw new InvalidOperationException(LocalizationManager.Get("Fehler_WartungsartWaehlen"));

        await stammdaten.SetWartungsplanAsync(typ.Id, art.Id, IntervallMonate);
        await LadenAsync();
    });

    private static void Fuellen<T>(ObservableCollection<T> ziel, IEnumerable<T> quelle)
    {
        ziel.Clear();
        foreach (var eintrag in quelle)
            ziel.Add(eintrag);
    }
}


/// <summary>
/// Anzeigezeile eines Wartungsplans.
/// </summary>
/// <param name="Artikeltyp">Bezeichnung des Artikeltyps.</param>
/// <param name="Wartungsart">Name der Wartungsart.</param>
/// <param name="IntervallMonate">Intervall in Monaten.</param>
public record PlanZeile(string Artikeltyp, string Wartungsart, int IntervallMonate);
