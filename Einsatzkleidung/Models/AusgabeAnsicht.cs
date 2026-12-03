namespace Einsatzkleidung.Models;


/// <summary>
/// Zeile der Ausgabe-Historie mit aufgelösten Namen.
/// </summary>
public class AusgabeAnsicht
{
    public long Id { get; set; }

    public long ArtikelId { get; set; }

    public string Inventarnummer { get; set; } = string.Empty;

    public string Artikeltyp { get; set; } = string.Empty;

    public long PersonId { get; set; }

    public string Person { get; set; } = string.Empty;

    public string Einheit { get; set; } = string.Empty;

    public DateTime Von { get; set; }

    public DateTime? Bis { get; set; }

    public bool IstOffen => Bis is null;
}
