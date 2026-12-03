namespace Einsatzkleidung.Models;


/// <summary>
/// Art eines Ausrüstungsstücks, z. B. Einsatzjacke oder Helm.
/// </summary>
public class Artikeltyp
{
    public long Id { get; set; }

    public long KategorieId { get; set; }

    public string Bezeichnung { get; set; } = string.Empty;
}
