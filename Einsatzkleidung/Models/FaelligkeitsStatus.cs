namespace Einsatzkleidung.Models;


/// <summary>
/// Abgeleiteter Status einer Wartung. Wird nie gespeichert, sondern aus dem Datum berechnet.
/// </summary>
public enum FaelligkeitsStatus
{
    Ok = 0,
    BaldFaellig = 1,
    Ueberfaellig = 2,
}
