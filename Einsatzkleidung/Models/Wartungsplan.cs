namespace Einsatzkleidung.Models;


/// <summary>
/// Regel, in welchem Abstand ein Artikeltyp gewartet werden muss.
/// </summary>
public class Wartungsplan
{
    public long Id { get; set; }

    public long ArtikeltypId { get; set; }

    public long WartungsartId { get; set; }

    public int IntervallMonate { get; set; }
}
