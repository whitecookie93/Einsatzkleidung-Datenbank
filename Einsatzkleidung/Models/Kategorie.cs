namespace Einsatzkleidung.Models;


/// <summary>
/// Oberbegriff für Artikeltypen, z. B. Schutzkleidung oder Kopfschutz.
/// </summary>
public class Kategorie
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
