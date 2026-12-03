namespace Einsatzkleidung.Models;


/// <summary>
/// Zeile der Artikelliste mit aufgelösten Namen, aktuellem Träger und Wartungsstand.
/// </summary>
public class ArtikelAnsicht
{
    public long Id { get; set; }

    public string Inventarnummer { get; set; } = string.Empty;

    public long ArtikeltypId { get; set; }

    public string Artikeltyp { get; set; } = string.Empty;

    public string? Groesse { get; set; }

    public Besitzmodus Besitzmodus { get; set; }

    public Zustand Zustand { get; set; }

    public long? PersonId { get; set; }

    public string? Person { get; set; }

    public long? EinheitId { get; set; }

    public string? Einheit { get; set; }

    public bool InWartung { get; set; }
}
