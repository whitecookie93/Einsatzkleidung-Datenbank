namespace Einsatzkleidung.ViewModels;


/// <summary>
/// Eintrag einer Filter-Auswahl. <see cref="Id"/> ist <c>null</c> für "Alle".
/// </summary>
/// <param name="Id">Id des gewählten Datensatzes oder <c>null</c> für "Alle".</param>
/// <param name="Name">Anzeigename.</param>
public record Auswahl(long? Id, string Name);
