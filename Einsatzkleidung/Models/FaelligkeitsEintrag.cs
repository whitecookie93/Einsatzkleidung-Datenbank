namespace Einsatzkleidung.Models;


/// <summary>
/// Berechnete Fälligkeit einer Wartung für einen Artikel (Anzeige in Dashboard und Wartungsliste).
/// </summary>
/// <param name="ArtikelId">Id des Artikels.</param>
/// <param name="Inventarnummer">Inventarnummer des Artikels.</param>
/// <param name="Artikeltyp">Bezeichnung des Artikeltyps.</param>
/// <param name="WartungsartId">Id der fälligen Wartungsart.</param>
/// <param name="Wartungsart">Name der fälligen Wartungsart.</param>
/// <param name="FaelligAm">Fälligkeitsdatum.</param>
/// <param name="Status">Abgeleiteter Status.</param>
/// <param name="EinheitId">Einheit des aktuellen Trägers, oder <c>null</c> ohne offene Ausgabe.</param>
/// <param name="Einheit">Name der Einheit des Trägers.</param>
/// <param name="Person">Name des aktuellen Trägers.</param>
public record FaelligkeitsEintrag(
    long ArtikelId,
    string Inventarnummer,
    string Artikeltyp,
    long WartungsartId,
    string Wartungsart,
    DateTime FaelligAm,
    FaelligkeitsStatus Status,
    long? EinheitId,
    string? Einheit,
    string? Person);
