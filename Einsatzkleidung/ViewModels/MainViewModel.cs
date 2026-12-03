using CommunityToolkit.Mvvm.ComponentModel;

namespace Einsatzkleidung.ViewModels;


/// <summary>
/// Hauptfenster: hält die Tabs und lädt sie beim Wechsel neu, damit alle Seiten aktuell bleiben.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private int _selectedTabIndex;

    /// <summary>
    /// Erstellt das Hauptfenster-ViewModel.
    /// </summary>
    public MainViewModel(
        DashboardViewModel dashboard,
        ArtikelViewModel artikel,
        PersonenViewModel personen,
        StammdatenViewModel stammdaten)
    {
        Dashboard = dashboard ?? throw new ArgumentNullException(nameof(dashboard));
        Artikel = artikel ?? throw new ArgumentNullException(nameof(artikel));
        Personen = personen ?? throw new ArgumentNullException(nameof(personen));
        Stammdaten = stammdaten ?? throw new ArgumentNullException(nameof(stammdaten));

        // Zähler am Wartungs-Tab aktuell halten
        Dashboard.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DashboardViewModel.AnzahlHandlungsbedarf))
                OnPropertyChanged(nameof(DashboardTitelZaehler));
        };
    }

    public DashboardViewModel Dashboard { get; }

    public ArtikelViewModel Artikel { get; }

    public PersonenViewModel Personen { get; }

    public StammdatenViewModel Stammdaten { get; }

    /// <summary>Anzahl offener Wartungs-Hinweise für das Badge im Tab-Titel.</summary>
    public int DashboardTitelZaehler => Dashboard.AnzahlHandlungsbedarf;

    partial void OnSelectedTabIndexChanged(int value)
    {
        switch (value)
        {
            case 0: Dashboard.LadenCommand.Execute(null); break;
            case 1: Artikel.LadenCommand.Execute(null); break;
            case 2: Personen.LadenCommand.Execute(null); break;
            case 3: Stammdaten.LadenCommand.Execute(null); break;
        }
    }

    /// <summary>
    /// Lädt beim Start alle Seiten.
    /// </summary>
    public async Task InitializeAsync()
    {
        await Stammdaten.LadenCommand.ExecuteAsync(null);
        await Artikel.LadenCommand.ExecuteAsync(null);
        await Personen.LadenCommand.ExecuteAsync(null);
        await Dashboard.LadenCommand.ExecuteAsync(null);
    }
}
