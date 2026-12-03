using System.Windows;

using Einsatzkleidung.Data;
using Einsatzkleidung.Localization;
using Einsatzkleidung.Services;
using Einsatzkleidung.ViewModels;

namespace Einsatzkleidung;


/// <summary>
/// Startpunkt der Anwendung: Sprache laden, Datenbank anlegen, Objekte verdrahten, Fenster zeigen.
/// </summary>
public partial class App : Application
{
    private const string DefaultLanguage = "de";

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        LocalizationManager.ApplyLanguage(this, DefaultLanguage);

        try
        {
            var database = new Database(Database.DefaultFilePath);
            await database.InitializeAsync();

            var stammdaten = new StammdatenRepository(database);
            var personen = new PersonRepository(database);
            var artikel = new ArtikelRepository(database);
            var ausgabe = new AusgabeService(database);
            var wartung = new WartungService(database);

            var main = new MainViewModel(
                new DashboardViewModel(stammdaten, wartung),
                new ArtikelViewModel(artikel, stammdaten, personen, ausgabe, wartung),
                new PersonenViewModel(stammdaten, personen),
                new StammdatenViewModel(stammdaten));

            var window = new MainWindow { DataContext = main };
            window.Show();

            await main.InitializeAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocalizationManager.Get("App_Titel"), MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
