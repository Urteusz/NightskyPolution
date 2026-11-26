using System;
using NightSkySimulation.Model;

namespace NightSkySimulation.Simulation
{
    public readonly struct GlowModelParameters
    {
        public readonly float Alpha; // Wykładnik spadku wpływu z odległością.
        public readonly float R0Km; // Wygładzenie przy źródle, km.
        public readonly float C; // Mnożnik kalibracyjny.
        public readonly float Mu0; // Naturalne tło, mag/arcsec².
        public readonly float PRef; // Populacja odniesienia.
        public readonly float ARefKm2; // Powierzchnia odniesienia, km².
        public readonly float GammaScale; // Wspólny mnożnik γ stref (s).
        // Szacunkowe γ dla typów oświetlenia stref.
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
            alpha: 2.5f, // Prawo Walkera wg Garstanga.
            r0Km: 4.85f, // Dopasowanie Garstanga do Denver.
            c: 15.54f, // Dopasowanie Garstanga do Boulder.
            mu0: 22f, // Falchi (2016), Garstang.
            pRef: 100000f, // Skala odniesienia Garstanga.
            aRefKm2: 1f, // Przyjęte w projekcie.
            gammaScale: 1f); // Bez skalowania γ.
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
