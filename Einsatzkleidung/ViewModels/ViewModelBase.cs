using CommunityToolkit.Mvvm.ComponentModel;

using Einsatzkleidung.Localization;

using Microsoft.Data.Sqlite;

namespace Einsatzkleidung.ViewModels;


/// <summary>
/// Gemeinsame Basis der ViewModels mit Fehlermeldung für erwartbare Regelverstöße.
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    private const int SqliteConstraintError = 19;

    [ObservableProperty]
    private string _meldung = string.Empty;

    /// <summary>
    /// Führt eine Aktion aus und zeigt erwartbare Fehler (Geschäftsregeln, Duplikate) als Meldung an.
    /// </summary>
    protected async Task AusfuehrenAsync(Func<Task> aktion)
    {
        Meldung = string.Empty;
        try
        {
            await aktion();
        }
        catch (InvalidOperationException ex)
        {
            Meldung = ex.Message;
        }
        catch (ArgumentException ex)
        {
            Meldung = ex.Message;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == SqliteConstraintError)
        {
            Meldung = LocalizationManager.Get("Fehler_Duplikat");
        }
    }

    /// <summary>
    /// Baut eine Auswahlliste mit "Alle" als erstem Eintrag.
    /// </summary>
    protected static List<Auswahl> MitAlle(IEnumerable<Auswahl> eintraege) =>
        [new Auswahl(null, LocalizationManager.Get("Filter_Alle")), .. eintraege];
}
