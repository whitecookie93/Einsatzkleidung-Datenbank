namespace Einsatzkleidung.Models;


/// <summary>
/// Ein einzelnes Ausrüstungsstück im Bestand.
/// </summary>
public class Artikel
{
    public long Id { get; set; }

    public long ArtikeltypId { get; set; }

    public string Inventarnummer { get; set; } = string.Empty;

    public long? GroesseId { get; set; }

    public Besitzmodus Besitzmodus { get; set; }

    public Zustand Zustand { get; set; } = Zustand.Neu;

    public DateTime Anschaffungsdatum { get; set; } = DateTime.Today;
}
