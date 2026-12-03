namespace Einsatzkleidung.Models;


/// <summary>
/// Art einer Wartung, z. B. Wäsche, Prüfung oder Reparatur.
/// </summary>
public class Wartungsart
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
