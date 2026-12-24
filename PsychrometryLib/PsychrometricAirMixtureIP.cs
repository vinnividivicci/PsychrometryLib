/**************************
 * MIT License
 * 
 * Copyright (c) 2008 Vincent Cadoret

 * Permission is hereby granted, free of charge, to any person obtaining a copy of 
 * this software and associated documentation files (the "Software"), to deal in the 
 * Software without restriction, including without limitation the rights to use, copy, 
 * modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, 
 * and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
 * 
 * The above copyright notice and this permission notice shall be included in all copies or substantial 
 * portions of the Software.
 * 
 * THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT 
 * LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. 
 * IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, 
 * WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE 
 * SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
 **************************/

using System;

namespace PsychrometryLib
{
    /// <summary>
    /// The class PsychrometricAirMixtureIP represents a mix of two PsychrometricPointIP objects.
    /// All calculations are performed in their respective native units [IP].
    /// </summary>
    public class PsychrometricAirMixtureIP : PsychrometricPointIP
    {
        #region Private Variables

        #endregion
        #region Getters/Setters

        #endregion
        #region Constructors

        /// <summary>
        /// Create an air mixture using two PsychrometricPoints [IP Units] and calculate
        /// the results.
        /// </summary>
        /// <param name="p1">First PsychrometricPoint [IP Units] for mixture.</param>
        /// <param name="p2">Second PsychrometricPoint [IP Units] for mixture.</param>
        public PsychrometricAirMixtureIP(PsychrometricPointIP p1, PsychrometricPointIP p2)
        {
            CalcMixture(p1, p2);
        }

        #endregion
        #region Supporting Methods

        /// <summary>
        /// Calculate all properties for the mixture [IP Units]
        /// </summary>
        /// <param name="p1">First PsychrometricPoint [IP Units] for mixture.</param>
        /// <param name="p2">Second PsychrometricPoint [IP Units] for mixture.</param>
        private void CalcMixture(PsychrometricPointIP p1, PsychrometricPointIP p2)
        {
            //  Check for invalid values
            if (p1.VolumetricFlowRateInCFM <= 0 || p2.VolumetricFlowRateInCFM <= 0)
            {
                throw new VolumeCannotBeZero();
            }
            else if (p1.MassicFlowInPoundsPerMinute <= 0 || p2.MassicFlowInPoundsPerMinute <= 0)
            {
                throw new MassCannotBeZero();
            }

            //  Add Flow Rates to get total flow rate
            decimal totalFlowRate = p1.VolumetricFlowRateInCFM + p2.VolumetricFlowRateInCFM;
            this._flowRate = totalFlowRate;

            //  Assign altitude from point 1.
            this._alt = p1.AltitudeInFeet;

            //  Mixing conserves water and energy, so those are what get averaged by mass.
            //  Temperatures do not: averaging the wet-bulbs can be wrong by more than 30 points of RH.
            decimal W = GenericMassRatio(p1.HumidityRatioInPoundsPerPound, p1.MassicFlowInPoundsPerMinute,
                p2.HumidityRatioInPoundsPerPound, p2.MassicFlowInPoundsPerMinute);

            decimal h = GenericMassRatio(p1.EnthalpyInBtuPerPound, p1.MassicFlowInPoundsPerMinute,
                p2.EnthalpyInBtuPerPound, p2.MassicFlowInPoundsPerMinute);

            //  ASHRAE Eq. (32) solved for the Dry-Bulb Temperature
            decimal Db = (h - (1061 * W)) / (Convert.ToDecimal(0.240) + (Convert.ToDecimal(0.444) * W));
            decimal P = CalcAtmPressurePsia(this._alt);

            if (W <= CalcWs(CalcPws(Db), P))
            {
                this.CalcAllUsingDbGrains(Db, W * 7000);
            }
            else
            {
                //  The mix is past saturation: the excess water condenses as fog and warms the air.
                this.CalcAllUsingDbRH(FindFogTemperature(Db, W, h, P), 1);
            }
        }

        /// <summary>
        /// Temperature of saturated air that carries the rest of its water as fog.
        /// </summary>
        /// <param name="DbDegF">Dry-Bulb Temperature if nothing condensed [Deg. F]</param>
        /// <param name="W">Total water, vapor and fog [lbH2O/lbAIR]</param>
        /// <param name="h">Total enthalpy [Btu/lb]</param>
        /// <param name="P">Atmospheric Pressure [psia]</param>
        /// <returns>Temperature [Deg. F]</returns>
        private static decimal FindFogTemperature(decimal DbDegF, decimal W, decimal h, decimal P)
        {
            decimal low = DbDegF;
            decimal high = 392; //  CalcPws covers up to 392 Deg. F

            for (int i = 0; i < 60; i++)
            {
                decimal middle = (low + high) / 2;
                decimal Pws = CalcPws(middle);
                bool tooHot = true;

                //  Above boiling, or once all the water fits as vapor, it is certainly too hot.
                if (Pws < P)
                {
                    decimal Ws = CalcWs(Pws, P);
                    tooHot = Ws >= W || CalcH(middle, Ws) + ((W - Ws) * CalcHCondensed(middle)) > h;
                }

                if (tooHot)
                {
                    high = middle;
                }
                else
                {
                    low = middle;
                }
            }

            return (low + high) / 2;
        }

        /// <summary>
        /// Enthalpy of liquid water, or of ice below freezing [Btu/lb]
        /// </summary>
        /// <param name="TDegF">Temperature [Deg. F]</param>
        private static decimal CalcHCondensed(decimal TDegF)
        {
            return TDegF >= 32 ? TDegF - 32 : Convert.ToDecimal(-143.35) - (Convert.ToDecimal(0.5) * (32 - TDegF));
        }

        /// <summary>
        /// Generic Mass Ratio Calculation
        /// </summary>
        /// <param name="x1">Any psychrometric value. Must be of same type as x2.</param>
        /// <param name="mass1">Mass 1</param>
        /// <param name="x2">Any psychrometric value. Must be of same type as x1.</param>
        /// <param name="mass2">Mass 2</param>
        /// <returns></returns>
        protected decimal GenericMassRatio(decimal x1, decimal mass1, decimal x2, decimal mass2)
        {
            return ((x1 * mass1) + (x2 * mass2)) / (mass1 + mass2);
        }

        #endregion
    }
}
