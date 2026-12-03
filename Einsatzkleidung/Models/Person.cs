namespace Einsatzkleidung.Models;


/// <summary>
/// Ein Feuerwehrmann bzw. eine Feuerwehrfrau einer Einheit.
/// </summary>
public class Person
{
    public long Id { get; set; }

    public long EinheitId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Personalnummer { get; set; } = string.Empty;

    public bool Aktiv { get; set; } = true;
}
