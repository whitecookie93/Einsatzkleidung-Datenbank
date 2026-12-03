using System.Windows;

namespace Einsatzkleidung.Localization;


/// <summary>
/// Lädt die Sprachdatei der Anwendung und liefert Texte für Code-Behind und ViewModels.
/// </summary>
public static class LocalizationManager
{
    private const string PackPrefix = "pack://application:,,,/Einsatzkleidung;component/Localization/";

    /// <summary>
    /// Ersetzt die Sprach-Dictionaries der Anwendung durch die gewünschte Sprache.
    /// </summary>
    /// <param name="app">Die laufende Anwendung.</param>
    /// <param name="languageCode">Sprachkürzel, z. B. <c>de</c>.</param>
    public static void ApplyLanguage(Application app, string languageCode)
    {
        ArgumentNullException.ThrowIfNull(app);

        var merged = app.Resources.MergedDictionaries;
        foreach (var existing in merged
                     .Where(d => d.Source != null && d.Source.OriginalString.StartsWith(PackPrefix))
                     .ToList())
        {
            merged.Remove(existing);
        }

        merged.Add(new ResourceDictionary
        {
            Source = new Uri($"{PackPrefix}Strings.{languageCode}.xaml", UriKind.Absolute),
        });
    }

    /// <summary>
    /// Liefert den Text zu einem Schlüssel. Bei fehlendem Eintrag wird der Schlüssel selbst zurückgegeben.
    /// </summary>
    public static string Get(string key) =>
        Application.Current?.TryFindResource(key) is string text ? text : key;
}
