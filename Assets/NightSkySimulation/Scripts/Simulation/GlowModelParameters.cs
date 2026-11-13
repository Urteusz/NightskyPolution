using System;
using NightSkySimulation.Model;

namespace NightSkySimulation.Simulation
{
    public readonly struct GlowModelParameters
    {
        public readonly float Alpha; // Szybkość spadku wpływu z odległością
        public readonly float R0Km; // Wygładzenie przy źródle w km
        public readonly float C; // Mnożnik kalibracyjny
        public readonly float Mu0; // Naturalne tło w mag/arcsec kwadrat
        public readonly float PRef; // Populacja odniesienia
        public readonly float ARefKm2; // Powierzchnia odniesienia w km kwad
        public readonly float GammaScale; // Wspólny mnożnik emisji stref (s)
        // Oszacowania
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
            alpha: 2.5f, // Garstang  prawo Walkera.
            r0Km: 4.85f, // Dopasowanie do Denver, Garstang 
            c: 15.54f, // Dopasowanie do Boulder, Garstang
            mu0: 22f, // Falchi 2016,  Garstang 
            pRef: 100000f, // Skala odniesienia: Garstang
            aRefKm2: 1f, // Projektowa jednostka odniesienia
            gammaScale: 1f); // Domyślnie bez zmiany gamma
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
