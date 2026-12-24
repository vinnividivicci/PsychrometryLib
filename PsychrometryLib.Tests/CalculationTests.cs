using System;
using PsychrometryLib;
using Xunit;

/// <summary>
/// Reference values come from PsychroLib 2.5.0 (https://github.com/psychrometrics/psychrolib),
/// an independent implementation of ASHRAE Handbook, Fundamentals 2017, chapter 1.
/// Columns: dry-bulb, RH, altitude, wet-bulb, dew point, humidity ratio (g/kg or gr/lb), enthalpy.
/// </summary>
public class PointTests
{
    private static void Near(double expected, decimal actual, double tolerance) =>
        Assert.InRange((double)actual, expected - tolerance, expected + tolerance);

    [Theory]
    [InlineData(-30, 0.5, 0, -30.3084, -36.4845, 0.1167, -29.8947)]
    [InlineData(-20, 0.1, 0, -21.3853, -41.9135, 0.0634, -19.9638)]
    [InlineData(-5, 0.7, 0, -6.3346, -9.1084, 1.7311, -0.7167)]
    [InlineData(2, 0.5, 1500, -1.7010, -6.5060, 2.6072, 8.5423)]
    [InlineData(5, 0.1, 1500, -3.0498, -21.7436, 0.6424, 6.6427)]
    [InlineData(10, 0.9, 0, 9.1572, 8.4372, 6.8586, 27.3410)]
    [InlineData(22, 0.5, 0, 15.4256, 11.1101, 8.2242, 43.0374)]
    [InlineData(24, 0.6, 1609, 18.2649, 15.7629, 13.6447, 58.8784)]
    [InlineData(35, 0.3, 0, 21.5236, 14.8436, 10.5389, 62.2538)]
    [InlineData(50, 0.9, 0, 48.1019, 47.8927, 76.6304, 249.0793)]
    public void SI(double db, double rh, double altitude, double wb, double td, double grams, double h)
    {
        var fromRh = new PsychrometricPointSI((decimal)altitude);
        fromRh.CalcAllUsingDbRH((decimal)db, (decimal)rh);
        var fromWb = new PsychrometricPointSI((decimal)altitude);
        fromWb.CalcAllUsingDbWb((decimal)db, (decimal)wb);
        var fromTd = new PsychrometricPointSI((decimal)altitude);
        fromTd.CalcAllUsingDbTd((decimal)db, (decimal)td);

        foreach (var p in new[] { fromRh, fromWb, fromTd })
        {
            Near(rh * 100, p.RelativeHumidityPercentage, 0.05);
            Near(wb, p.WetBulbTemperature, 0.005);
            Near(td, p.DewPointTemperature, 0.02);
            Near(grams, p.HumidityRatioGramsPerKilogram, 0.005);
            Near(h, p.Enthalpy, 0.01);
        }
    }

    [Theory]
    [InlineData(-20, 0.1, 0, -21.1163, -56.8368, 0.1833, -4.7725)]
    [InlineData(0, 0.5, 0, -1.6595, -12.8595, 2.7423, 0.4157)]
    [InlineData(15, 0.9, 0, 14.3965, 12.8644, 10.5831, 5.2142)]
    [InlineData(36, 0.5, 0, 29.8729, 20.6197, 15.4635, 11.0191)]
    [InlineData(45, 0.1, 5000, 28.8804, -4.2791, 5.2598, 11.6123)]
    [InlineData(71, 0.7, 0, 64.3031, 60.7314, 79.3631, 29.4266)]
    [InlineData(75, 0.5, 5280, 61.7173, 55.1199, 78.7693, 30.3139)]
    [InlineData(95, 0.4, 0, 75.0763, 66.8924, 98.9212, 38.3897)]
    [InlineData(120, 0.9, 0, 116.6277, 116.2365, 504.1781, 109.0565)]
    public void IP(double db, double rh, double altitude, double wb, double td, double grains, double h)
    {
        var fromRh = new PsychrometricPointIP((decimal)altitude);
        fromRh.CalcAllUsingDbRH((decimal)db, (decimal)rh);
        var fromWb = new PsychrometricPointIP((decimal)altitude);
        fromWb.CalcAllUsingDbWb((decimal)db, (decimal)wb);
        var fromTd = new PsychrometricPointIP((decimal)altitude);
        fromTd.CalcAllUsingDbTd((decimal)db, (decimal)td);

        foreach (var p in new[] { fromRh, fromWb, fromTd })
        {
            Near(rh * 100, p.RelativeHumidityPercentage, 0.05);
            Near(wb, p.WetBulbTemperatureInDegF, 0.005);
            Near(td, p.DewPointTemperatureInDegF, 0.03);
            Near(grains, p.HumidityRatioGrainsPerPound, 0.05);
            Near(h, p.EnthalpyInBtuPerPound, 0.01);
        }
    }

    [Fact]
    public void ResultsDoNotDependOnWhatWasCalculatedBefore()
    {
        var used = new PsychrometricPointIP();
        used.CalcAllUsingDbRH(-10, 0.5m);
        used.CalcAllUsingDbRH(71, 0.7m);
        var fresh = new PsychrometricPointIP();
        fresh.CalcAllUsingDbRH(71, 0.7m);

        Assert.Equal(fresh.DewPointTemperatureInDegF, used.DewPointTemperatureInDegF);
        Assert.Equal(fresh.WetBulbTemperatureInDegF, used.WetBulbTemperatureInDegF);
        Near(60.73, fresh.DewPointTemperatureInDegF, 0.01);
    }

    [Fact]
    public void WetBulbMovesSmoothlyThroughFreezing()
    {
        decimal last = decimal.MinValue;
        for (decimal rh = 0.01m; rh < 0.2m; rh += 0.001m)
        {
            var p = new PsychrometricPointSI();
            p.CalcAllUsingDbRH(10, rh);
            Assert.True(p.WetBulbTemperature > last, $"RH {rh}");
            last = p.WetBulbTemperature;
        }
    }

    [Fact]
    public void AlmostSaturatedAirDoesNotThrow()
    {
        foreach (var rh in new[] { 0.99m, 0.999999m, 0.999999999999999999999999m, 1m })
        {
            var si = new PsychrometricPointSI();
            si.CalcAllUsingDbRH(20, rh);
            Assert.True(si.DewPointTemperature <= si.DryBulbTemperature);
            var ip = new PsychrometricPointIP();
            ip.CalcAllUsingDbRH(20, rh);
            Assert.True(ip.DewPointTemperatureInDegF <= ip.DryBulbTemperatureInDegF);
        }
    }

    [Fact]
    public void LitersPerSecondBecomeKilogramsPerSecond()
    {
        var p = new PsychrometricPointSI(0, 1000);
        p.CalcAllUsingDbRH(20, 0.5m);
        Near(1 / 0.8402, p.MassicFlowKilogramsPerSecond, 0.001); // 1 m3/s of air at 0.840 m3/kg
    }
}

public class MixtureTests
{
    private static decimal Average(decimal x1, decimal m1, decimal x2, decimal m2) => ((x1 * m1) + (x2 * m2)) / (m1 + m2);

    [Theory]
    [InlineData(-10, 0.8, 24, 0.5)]
    [InlineData(35, 0.5, 24, 0.5)]
    [InlineData(-25, 0.6, 21, 0.3)]
    [InlineData(40, 0.1, 5, 0.9)]
    public void ConservesWaterAndEnergySI(double t1, double rh1, double t2, double rh2)
    {
        var a = new PsychrometricPointSI(300, 400);
        a.CalcAllUsingDbRH((decimal)t1, (decimal)rh1);
        var b = new PsychrometricPointSI(300, 700);
        b.CalcAllUsingDbRH((decimal)t2, (decimal)rh2);
        var mix = new PsychrometricAirMixtureSI(a, b);

        decimal ma = a.MassicFlowKilogramsPerSecond, mb = b.MassicFlowKilogramsPerSecond;
        Assert.Equal((double)Average(a.HumidityRatio, ma, b.HumidityRatio, mb), (double)mix.HumidityRatio, 9);
        Assert.Equal((double)Average(a.Enthalpy, ma, b.Enthalpy, mb), (double)mix.Enthalpy, 6);
    }

    [Theory]
    [InlineData(10, 0.8, 75, 0.5)]
    [InlineData(95, 0.5, 75, 0.5)]
    [InlineData(-10, 0.6, 70, 0.3)]
    public void ConservesWaterAndEnergyIP(double t1, double rh1, double t2, double rh2)
    {
        var a = new PsychrometricPointIP(1000, 400);
        a.CalcAllUsingDbRH((decimal)t1, (decimal)rh1);
        var b = new PsychrometricPointIP(1000, 700);
        b.CalcAllUsingDbRH((decimal)t2, (decimal)rh2);
        var mix = new PsychrometricAirMixtureIP(a, b);

        decimal ma = a.MassicFlowInPoundsPerMinute, mb = b.MassicFlowInPoundsPerMinute;
        Assert.Equal((double)Average(a.HumidityRatioInPoundsPerPound, ma, b.HumidityRatioInPoundsPerPound, mb), (double)mix.HumidityRatioInPoundsPerPound, 9);
        Assert.Equal((double)Average(a.EnthalpyInBtuPerPound, ma, b.EnthalpyInBtuPerPound, mb), (double)mix.EnthalpyInBtuPerPound, 6);
    }

    [Fact]
    public void WinterIntakeIsNotDry()
    {
        // Equal masses of -10 C, 80 % and 24 C, 50 % air. Averaging the wet-bulbs used to give 52 %.
        var cold = new PsychrometricPointSI(0, 1000);
        cold.CalcAllUsingDbRH(-10, 0.8m);
        var room = new PsychrometricPointSI();
        room.CalcAllUsingDbRH(24, 0.5m);
        room = new PsychrometricPointSI(0, 1000 * room.SpecificVolume / cold.SpecificVolume);
        room.CalcAllUsingDbRH(24, 0.5m);

        var mix = new PsychrometricAirMixtureSI(cold, room);
        Assert.InRange(mix.RelativeHumidityPercentage, 84, 85);
    }

    [Fact]
    public void ColdAndHumidAirMakeFog()
    {
        var cold = new PsychrometricPointSI(0, 1000);
        cold.CalcAllUsingDbRH(-10, 0.9m);
        var humid = new PsychrometricPointSI(0, 1000);
        humid.CalcAllUsingDbRH(30, 0.9m);
        var mix = new PsychrometricAirMixtureSI(cold, humid);

        decimal mc = cold.MassicFlowKilogramsPerSecond, mh = humid.MassicFlowKilogramsPerSecond;
        decimal water = Average(cold.HumidityRatio, mc, humid.HumidityRatio, mh);
        decimal energy = Average(cold.Enthalpy, mc, humid.Enthalpy, mh);
        decimal fog = water - mix.HumidityRatio;

        Assert.Equal(100m, mix.RelativeHumidityPercentage);
        Assert.True(fog > 0.001m);
        Assert.Equal((double)energy, (double)(mix.Enthalpy + (fog * 4.186m * mix.DryBulbTemperature)), 6);
    }

    [Fact]
    public void FogInIPMatchesSI()
    {
        var cold = new PsychrometricPointIP(0, 1000);
        cold.CalcAllUsingDbRH(14, 0.9m);
        var humid = new PsychrometricPointIP(0, 1000);
        humid.CalcAllUsingDbRH(86, 0.9m);
        var ip = new PsychrometricAirMixtureIP(cold, humid);

        var coldSI = new PsychrometricPointSI(0, 1000);
        coldSI.CalcAllUsingDbRH(-10, 0.9m);
        var humidSI = new PsychrometricPointSI(0, 1000);
        humidSI.CalcAllUsingDbRH(30, 0.9m);
        var si = new PsychrometricAirMixtureSI(coldSI, humidSI);

        Assert.Equal(100m, ip.RelativeHumidityPercentage);
        Assert.InRange((double)ip.DryBulbTemperatureInDegF, ((double)si.DryBulbTemperature * 1.8) + 32 - 0.1, ((double)si.DryBulbTemperature * 1.8) + 32 + 0.1);
    }
}
