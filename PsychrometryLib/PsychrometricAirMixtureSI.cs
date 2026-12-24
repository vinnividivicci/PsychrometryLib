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

namespace PsychrometryLib
{
    /// <summary>
    /// The class PsychrometricAirMixtureSI represents a mix of two PsychrometricPointSI objects.
    /// All calculations are performed in their respective native units [SI].
    /// </summary>
    public class PsychrometricAirMixtureSI : PsychrometricPointSI
    {
        #region Private Variables

        #endregion
        #region Getters/Setters



        #endregion
        #region Constructors

        /// <summary>
        /// Create an air mixture using two PsychrometricPoints [SI Units] and calculate
        /// the results.
        /// </summary>
        /// <param name="p1">First PsychrometricPoint [SI Units] for mixture.</param>
        /// <param name="p2">Second PsychrometricPoint [SI Units] for mixture.</param>
        public PsychrometricAirMixtureSI(PsychrometricPointSI p1, PsychrometricPointSI p2)
        {
            CalcMixture(p1, p2);
        }

        #endregion
        #region Supporting Methods

        /// <summary>
        /// Calculate all properties for the mixture [SI Units]
        /// </summary>
        /// <param name="p1">First PsychrometricPoint [SI Units] for mixture.</param>
        /// <param name="p2">Second PsychrometricPoint [SI Units] for mixture.</param>
        private void CalcMixture(PsychrometricPointSI p1, PsychrometricPointSI p2)
        {
            //  Check for invalid values
            if (p1.VolumetricFlowRateLitersPerSecond <= 0 || p2.VolumetricFlowRateLitersPerSecond <= 0)
            {
                throw new VolumeCannotBeZero();
            }
            else if (p1.MassicFlowKilogramsPerSecond <= 0 || p2.MassicFlowKilogramsPerSecond <= 0)
            {
                throw new MassCannotBeZero();
            }

            //  Add flow rates  to get total flow rate
            decimal totalFlowRate = p1.VolumetricFlowRateLitersPerSecond + p2.VolumetricFlowRateLitersPerSecond;
            this._flowRate = totalFlowRate;

            //  Assign altitude from point 1.
            this._alt = p1.AltitudeInMeters;

            //  Mixing conserves water and energy, so those are what get averaged by mass.
            //  Temperatures do not: averaging the wet-bulbs can be wrong by more than 30 points of RH.
            decimal W = GenericMassRatio(p1.HumidityRatio, p1.MassicFlowKilogramsPerSecond,
                p2.HumidityRatio, p2.MassicFlowKilogramsPerSecond);

            decimal h = GenericMassRatio(p1.Enthalpy, p1.MassicFlowKilogramsPerSecond,
                p2.Enthalpy, p2.MassicFlowKilogramsPerSecond);

            //  ASHRAE Eq. (32) solved for the Dry-Bulb Temperature
            decimal Db = (h - (2501 * W)) / ((decimal)1.006 + ((decimal)1.86 * W));
            decimal P = CalcAtmPressurePa(this._alt);

            if (W <= CalcWs(CalcPws(Db), P))
            {
                this.CalcAllUsingDbGrams(Db, W * 1000);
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
        /// <param name="DbDegC">Dry-Bulb Temperature if nothing condensed [Deg. C]</param>
        /// <param name="W">Total water, vapor and fog [kgH2O/kgAIR]</param>
        /// <param name="h">Total enthalpy [kJ/kg]</param>
        /// <param name="P">Atmospheric Pressure [Pa]</param>
        /// <returns>Temperature [Deg. C]</returns>
        private static decimal FindFogTemperature(decimal DbDegC, decimal W, decimal h, decimal P)
        {
            decimal low = DbDegC;
            decimal high = 200; //  CalcPws covers up to 200 Deg. C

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
        /// Enthalpy of liquid water, or of ice below freezing [kJ/kg]
        /// </summary>
        /// <param name="TDegC">Temperature [Deg. C]</param>
        private static decimal CalcHCondensed(decimal TDegC)
        {
            return TDegC >= 0 ? (decimal)4.186 * TDegC : (decimal)-333.4 + ((decimal)2.1 * TDegC);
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
