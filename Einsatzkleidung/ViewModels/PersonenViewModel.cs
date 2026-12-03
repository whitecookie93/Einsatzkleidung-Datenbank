using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzkleidung.Data;
using Einsatzkleidung.Localization;
using Einsatzkleidung.Models;

namespace Einsatzkleidung.ViewModels;


/// <summary>
/// Feuerwehrleute je Einheit mit ihren Kleidergrößen.
/// </summary>
public partial class PersonenViewModel(StammdatenRepository stammdaten, PersonRepository personen) : ViewModelBase
{
    private bool _laedt;

    [ObservableProperty]
    private Auswahl? _filterEinheit;

    [ObservableProperty]
    private Person? _selectedPerson;

    // Neue Person
    [ObservableProperty]
    private string _neuName = string.Empty;

    [ObservableProperty]
    private string _neuPersonalnummer = string.Empty;

    [ObservableProperty]
    private Einheit? _neuEinheit;

    public ObservableCollection<Auswahl> FilterEinheiten { get; } = [];

    public ObservableCollection<Einheit> Einheiten { get; } = [];

    public ObservableCollection<Person> Personen { get; } = [];

    public ObservableCollection<GroessenZeile> Groessen { get; } = [];

    partial void OnFilterEinheitChanged(Auswahl? value)
    {
        if (!_laedt)
            LadenCommand.Execute(null);
    }

    partial void OnSelectedPersonChanged(Person? value) => GroessenLadenCommand.Execute(null);

    [RelayCommand]
    private Task LadenAsync() => AusfuehrenAsync(async () =>
    {
        _laedt = true;
        try
        {
            var einheitId = FilterEinheit?.Id;
            var vorherigePerson = SelectedPerson?.Id;
            var einheiten = await stammdaten.GetEinheitenAsync();

            Einheiten.Clear();
            FilterEinheiten.Clear();
            foreach (var einheit in einheiten)
                Einheiten.Add(einheit);
            foreach (var eintrag in MitAlle(einheiten.Select(e => new Auswahl(e.Id, e.Name))))
                FilterEinheiten.Add(eintrag);

            FilterEinheit = FilterEinheiten.FirstOrDefault(e => e.Id == einheitId) ?? FilterEinheiten[0];

            Personen.Clear();
            foreach (var person in await personen.GetPersonenAsync(einheitId))
                Personen.Add(person);

            SelectedPerson = Personen.FirstOrDefault(p => p.Id == vorherigePerson);
        }
        finally
        {
            _laedt = false;
        }
    });

    [RelayCommand]
    private Task GroessenLadenAsync() => AusfuehrenAsync(async () =>
    {
        Groessen.Clear();
        if (SelectedPerson is null)
            return;

        var hinterlegt = await personen.GetGroessenAsync(SelectedPerson.Id);
        foreach (var typ in await stammdaten.GetArtikeltypenAsync())
        {
            var werte = await stammdaten.GetGroessenAsync(typ.Id);
            if (werte.Count == 0)
                continue;

            var aktuell = hinterlegt.TryGetValue(typ.Id, out var groesseId)
                ? werte.FirstOrDefault(g => g.Id == groesseId)
                : null;
            Groessen.Add(new GroessenZeile(typ, werte, aktuell));
        }
    });

    [RelayCommand]
    private Task GroessenSpeichernAsync() => AusfuehrenAsync(async () =>
    {
        var person = SelectedPerson ?? throw new InvalidOperationException(LocalizationManager.Get("Fehler_PersonWaehlen"));

        foreach (var zeile in Groessen.Where(z => z.SelectedGroesse is not null))
            await personen.SetGroesseAsync(person.Id, zeile.Typ.Id, zeile.SelectedGroesse!.Id);

        Meldung = LocalizationManager.Get("Status_Gespeichert");
    });

    [RelayCommand]
    private Task AnlegenAsync() => AusfuehrenAsync(async () =>
    {
        if (NeuEinheit is null)
            throw new InvalidOperationException(LocalizationManager.Get("Fehler_EinheitWaehlen"));

        await personen.AddPersonAsync(new Person
        {
            EinheitId = NeuEinheit.Id,
            Name = NeuName,
            Personalnummer = NeuPersonalnummer.Trim(),
        });
        NeuName = string.Empty;
        NeuPersonalnummer = string.Empty;
        await LadenAsync();
    });

    [RelayCommand]
    private Task DeaktivierenAsync() => AusfuehrenAsync(async () =>
    {
        var person = SelectedPerson ?? throw new InvalidOperationException(LocalizationManager.Get("Fehler_PersonWaehlen"));

        person.Aktiv = false;
        await personen.UpdatePersonAsync(person);
        await LadenAsync();
    });
}
