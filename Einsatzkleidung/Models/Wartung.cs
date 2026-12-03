namespace Einsatzkleidung.Models;


/// <summary>
/// Eine durchgeführte oder laufende Wartung eines Artikels. Ohne <see cref="Ende"/> ist der Artikel noch in der Wartung.
/// </summary>
public class Wartung
{
    public long Id { get; set; }

    public long ArtikelId { get; set; }

    public long WartungsartId { get; set; }

    public DateTime Beginn { get; set; } = DateTime.Today;

    public DateTime? Ende { get; set; }

    public string Notiz { get; set; } = string.Empty;
}
