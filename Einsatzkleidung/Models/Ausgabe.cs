namespace Einsatzkleidung.Models;


/// <summary>
/// Zuordnung eines Artikels zu einer Person. Eine Ausgabe ohne <see cref="Bis"/> ist noch offen.
/// </summary>
public class Ausgabe
{
    public long Id { get; set; }

    public long ArtikelId { get; set; }

    public long PersonId { get; set; }

    public DateTime Von { get; set; } = DateTime.Today;

    public DateTime? Bis { get; set; }
}
