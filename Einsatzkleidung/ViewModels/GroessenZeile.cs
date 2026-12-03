using CommunityToolkit.Mvvm.ComponentModel;

using Einsatzkleidung.Models;

namespace Einsatzkleidung.ViewModels;


/// <summary>
/// Zeile der Größen-Tabelle einer Person: ein Artikeltyp mit den wählbaren Größen.
/// </summary>
public partial class GroessenZeile(Artikeltyp typ, IReadOnlyList<Groesse> groessen, Groesse? aktuell) : ObservableObject
{
    public Artikeltyp Typ { get; } = typ;

    public IReadOnlyList<Groesse> Groessen { get; } = groessen;

    [ObservableProperty]
    private Groesse? _selectedGroesse = aktuell;
}
