# PsychrometryLib
Psychrometric analysis library for .NET
 
[![Build status](https://ci.appveyor.com/api/projects/status/dx6ll2mc3dyuj5al/branch/master?svg=true)](https://ci.appveyor.com/project/vinnividivicci/psychrometrylib/branch/master)

### Works for Metric (SI) and Imperial (IP) units
For basics on Psychrometric calculations see https://www.sciencedirect.com/topics/engineering/psychrometrics

## Test form overview
If you build the solution it will produce an executable file named "PsychrometricTest.exe".

This executable launches a windows form that looks like this:
![test form overview](readme_images/test_form_overview.jpg)

Usage:
1. Enter dry bulb temperature.
2. Enter wet-bulb temperature.
3. Optionally, enter the altitude.
4. Hit calculate

The library will calculate the rest of the properties.

> The screenshot is from an early version. For 71 °F dry-bulb and 65 °F wet-bulb the library now gives 72.9 % relative humidity, a 61.9 °F dew point and 82.8 gr/lb.

## Available calculations
- Given __Dry-bulb__ temperature (Db) and __Wet-bulb__ temperature (Wb), calculate the other humid air properties.
- Given __Dry-bulb__ temperature (Db) and __Relative humidity__ (RH), calculate the other humid air properties.
- Given __Dry-bulb temperature__ (Db) and __Dew point__ (Td), calculate the other humid air properties.
- Given __two psychrometric points with assigned VolumetricFlowRate and MassicFlow__, calculate the humid air properties of the resulting mixture.

## Accuracy
Results are tested against [PsychroLib](https://github.com/psychrometrics/psychrolib), an independent implementation of ASHRAE Fundamentals, with `dotnet test PsychrometryLib.Tests`. Temperatures agree within 0.01 degrees, from -30 to 50 °C and from -20 to 120 °F.

Corrected in December 2026. If you used an earlier version, check results that relied on these:
- **Dew point from dry-bulb and relative humidity** used a formula chosen from the wet-bulb of the *previous* calculation. A new IP point at 71 °F and 70 % gave 56.4 °F instead of 60.7 °F. The error grew with temperature, to almost 15 °F at 120 °F.
- **Dew point from dry-bulb and wet-bulb** used curve fits that drift badly in cold, dry air. It is now solved exactly from the saturation equations.
- **Mixing** averaged the two wet-bulb temperatures, which mixing does not conserve. Equal masses of -10 °C, 80 % air and 24 °C, 50 % air gave 52 % relative humidity instead of 84.5 %. It now conserves water and energy, including mixes that turn to fog.
- **Wet-bulbs below freezing** used the equation for liquid water instead of ice. 5 °C dry-bulb with a -1 °C wet-bulb gave 20 % relative humidity instead of 25 %.
- **SI mass flow** (`MassicFlowKilogramsPerSecond`) was 28.3 times too high, because it converted cubic feet instead of liters.

## Example uses
- Based on the interior dry-bulb temperature and relative humidity of a room, calculate the dew-point. This dewpoint is the temperature above which you must keep the interior surface of walls and windows in order to prevent condensation during the winter at those interior air conditions.

For code examples, see https://github.com/vinnividivicci/PsychrometryLib/blob/master/PsychrometricTest/PsychrometricPointsMixTest.cs and https://github.com/vinnividivicci/PsychrometryLib/blob/master/PsychrometricTest/PsychrometricPointsTestForm.cs
