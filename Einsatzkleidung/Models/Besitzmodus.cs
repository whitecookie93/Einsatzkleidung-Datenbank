namespace Einsatzkleidung.Models;


/// <summary>
/// Legt fest, wem ein Artikel gehört.
/// </summary>
public enum Besitzmodus
{
    /// <summary>Dauerhaft einer Person zugeordnet (z. B. Einsatzjacke).</summary>
    Personalisiert = 0,

    /// <summary>Gehört dem zentralen Pool und wird nur ausgeliehen.</summary>
    Pool = 1,
}
