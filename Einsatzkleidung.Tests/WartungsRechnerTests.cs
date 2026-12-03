using Einsatzkleidung.Models;
using Einsatzkleidung.Services;

namespace Einsatzkleidung.Tests;


public class WartungsRechnerTests
{
    private static readonly DateTime Heute = new(2026, 6, 15);

    [Fact]
    public void BerechneFaelligAm_OhneWartung_NutztAnschaffungsdatum()
    {
        var faellig = WartungsRechner.BerechneFaelligAm(null, new DateTime(2026, 1, 10), 6);

        Assert.Equal(new DateTime(2026, 7, 10), faellig);
    }

    [Fact]
    public void BerechneFaelligAm_MitWartung_NutztWartungsende()
    {
        var faellig = WartungsRechner.BerechneFaelligAm(new DateTime(2026, 3, 1), new DateTime(2020, 1, 1), 6);

        Assert.Equal(new DateTime(2026, 9, 1), faellig);
    }

    [Fact]
    public void BerechneFaelligAm_UngueltigesIntervall_WirftException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => WartungsRechner.BerechneFaelligAm(null, Heute, 0));
    }

    [Theory]
    [InlineData("2026-06-14", FaelligkeitsStatus.Ueberfaellig)]
    [InlineData("2026-06-15", FaelligkeitsStatus.BaldFaellig)]
    [InlineData("2026-07-15", FaelligkeitsStatus.BaldFaellig)]
    [InlineData("2026-07-16", FaelligkeitsStatus.Ok)]
    public void BestimmeStatus_Grenzen(string faelligAm, FaelligkeitsStatus erwartet)
    {
        var status = WartungsRechner.BestimmeStatus(DateTime.Parse(faelligAm), Heute);

        Assert.Equal(erwartet, status);
    }
}
