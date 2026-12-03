using Einsatzkleidung.Models;

namespace Einsatzkleidung.Services;


/// <summary>
/// Berechnet Fälligkeiten von Wartungen. Rein rechnerisch, ohne Datenbankzugriff.
/// </summary>
public static class WartungsRechner
{
    /// <summary>Anzahl Tage vor Fälligkeit, ab denen eine Wartung als "bald fällig" gilt.</summary>
    public const int VorwarnTage = 30;

    /// <summary>
    /// Berechnet das Fälligkeitsdatum.
    /// </summary>
    /// <param name="letzteWartungEnde">Ende der letzten Wartung dieser Art, oder <c>null</c> wenn es noch keine gab.</param>
    /// <param name="anschaffungsdatum">Wird verwendet, wenn es noch keine Wartung gab.</param>
    /// <param name="intervallMonate">Intervall des Wartungsplans in Monaten.</param>
    public static DateTime BerechneFaelligAm(DateTime? letzteWartungEnde, DateTime anschaffungsdatum, int intervallMonate)
    {
        if (intervallMonate <= 0)
            throw new ArgumentOutOfRangeException(nameof(intervallMonate), "Intervall muss größer 0 sein.");

        return (letzteWartungEnde ?? anschaffungsdatum).Date.AddMonths(intervallMonate);
    }

    /// <summary>
    /// Bestimmt den Status zu einem Fälligkeitsdatum.
    /// </summary>
    /// <param name="faelligAm">Fälligkeitsdatum.</param>
    /// <param name="heute">Stichtag, in der Regel <see cref="DateTime.Today"/>.</param>
    public static FaelligkeitsStatus BestimmeStatus(DateTime faelligAm, DateTime heute)
    {
        if (faelligAm.Date < heute.Date)
            return FaelligkeitsStatus.Ueberfaellig;

        if (faelligAm.Date <= heute.Date.AddDays(VorwarnTage))
            return FaelligkeitsStatus.BaldFaellig;

        return FaelligkeitsStatus.Ok;
    }
}
