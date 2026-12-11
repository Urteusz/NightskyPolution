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
        // Estimated emission factors for the zone lighting categories.
        public const float GammaIndustrialAverage = 0.144f;
        public const float GammaAirfieldLike = 0.325f;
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
            alpha: 2.5f,
            r0Km: 4.85f,
            c: 15.54f,
            mu0: 22f,
            pRef: 100000f,
            aRefKm2: 1f,
            gammaScale: 1f);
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
