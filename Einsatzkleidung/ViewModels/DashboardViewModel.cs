using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzkleidung.Data;
using Einsatzkleidung.Models;
using Einsatzkleidung.Services;

namespace Einsatzkleidung.ViewModels;


/// <summary>
/// Startseite: zeigt überfällige und bald fällige Wartungen, optional je Einheit.
/// </summary>
public partial class DashboardViewModel(StammdatenRepository stammdaten, WartungService wartung) : ViewModelBase
{
    private bool _laedt;

    [ObservableProperty]
    private int _anzahlUeberfaellig;

    [ObservableProperty]
    private int _anzahlBaldFaellig;

    [ObservableProperty]
    private Auswahl? _selectedEinheit;

    /// <summary>Einheiten-Filter inklusive "Alle".</summary>
    public ObservableCollection<Auswahl> Einheiten { get; } = [];

    /// <summary>Fällige Wartungen für die Anzeige.</summary>
    public ObservableCollection<FaelligkeitsEintrag> Eintraege { get; } = [];

    /// <summary>Anzahl aller Einträge mit Handlungsbedarf, für das Badge am Wartungs-Tab.</summary>
    public int AnzahlHandlungsbedarf => AnzahlUeberfaellig + AnzahlBaldFaellig;

    partial void OnAnzahlUeberfaelligChanged(int value) => OnPropertyChanged(nameof(AnzahlHandlungsbedarf));

    partial void OnAnzahlBaldFaelligChanged(int value) => OnPropertyChanged(nameof(AnzahlHandlungsbedarf));

    partial void OnSelectedEinheitChanged(Auswahl? value)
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
            var vorherigeEinheit = SelectedEinheit?.Id;
            var einheiten = await stammdaten.GetEinheitenAsync();

            Einheiten.Clear();
            foreach (var einheit in MitAlle(einheiten.Select(e => new Auswahl(e.Id, e.Name))))
                Einheiten.Add(einheit);

            SelectedEinheit = Einheiten.FirstOrDefault(e => e.Id == vorherigeEinheit) ?? Einheiten[0];

            var eintraege = await wartung.GetFaelligkeitenAsync(einheitId: SelectedEinheit.Id);
            Eintraege.Clear();
            foreach (var eintrag in eintraege)
                Eintraege.Add(eintrag);

            AnzahlUeberfaellig = eintraege.Count(e => e.Status == FaelligkeitsStatus.Ueberfaellig);
            AnzahlBaldFaellig = eintraege.Count(e => e.Status == FaelligkeitsStatus.BaldFaellig);
        }
        finally
        {
            _laedt = false;
        }
    });
}
