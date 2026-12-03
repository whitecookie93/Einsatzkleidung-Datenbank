namespace Einsatzkleidung.Models;


/// <summary>
/// Ein zulässiger Größenwert eines Artikeltyps (feste Werteliste).
/// </summary>
public class Groesse
{
    public long Id { get; set; }

    public long ArtikeltypId { get; set; }

    public string Wert { get; set; } = string.Empty;

    public int Sortierung { get; set; }
}
