using System;
using NightSkySimulation.Model;

namespace NightSkySimulation.Simulation
{
    public readonly struct GlowModelParameters
    {
        public readonly float Alpha;
        public readonly float R0Km;
        public readonly float C;
        public readonly float Mu0;
        public readonly float PRef;
        public readonly float ARefKm2;
        public readonly float GammaScale;

        // Kuechly et al. 2012: bf 1.72, bright area 18.24%; Garstang 1986:
        // Boulder 1532 people/km², gamma = 9.43 / 65.28 (project calibration).
        public const float GammaIndustrialAverage = 0.144f;
        // Kuechly et al. 2012: airfields bf 9.6, bright area 45.3%;
        // gamma = 21.19 / 65.28 (project calibration).
        public const float GammaAirfieldLike = 0.325f;
        // Conventional extreme scenario from Sprawozdanie 2.
        public const float GammaConventional = 1f;

        public GlowModelParameters(float alpha, float r0Km, float c, float mu0,
            float pRef, float aRefKm2, float gammaScale)
        {
            Alpha = alpha;
            R0Km = r0Km;
            C = c;
            Mu0 = mu0;
            PRef = pRef;
            ARefKm2 = aRefKm2;
            GammaScale = gammaScale;
        }

        public static GlowModelParameters Default => new GlowModelParameters(
            alpha: 2.5f, // Garstang 1986, PASP 98, p. 369: Walker law Q proportional to D^-2.5.
            r0Km: 4.85f, // Garstang 1986, Table III: Denver at 40 km, R = 57/56, K = 0.00503.
            c: 15.54f, // Garstang 1986, Table III: Boulder P = 77000, R = 670/56; c = 11.96/0.77.
            mu0: 22f, // Falchi et al. 2016, Sci. Adv., p. 2; Garstang 1986, Table III, mag/arcsec².
            pRef: 100000f, // Garstang 1986, section IIb: reference population in (P/100000)^0.1.
            aRefKm2: 1f, // Project reference area unit: 1 km².
            gammaScale: 1f); // Project sensitivity multiplier, neutral default.

        public GlowModelParameters WithGammaScale(float scale) =>
            new GlowModelParameters(Alpha, R0Km, C, Mu0, PRef, ARefKm2, scale);

        public static float BaseGamma(ZoneLightingType type)
        {
            switch (type)
            {
                case ZoneLightingType.IndustrialAverage: return GammaIndustrialAverage;
                case ZoneLightingType.AirfieldLike: return GammaAirfieldLike;
                case ZoneLightingType.Conventional: return GammaConventional;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown zone lighting type.");
            }
        }

        public float GammaFor(ZoneLightingType type) => BaseGamma(type) * GammaScale;
    }
}
