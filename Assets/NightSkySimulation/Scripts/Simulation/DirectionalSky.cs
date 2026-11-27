using System;
using System.Collections.Generic;
using NightSkySimulation.Model;
using UnityEngine;

namespace NightSkySimulation.Simulation
{
    public static class DirectionalSky
    {
        public const int Width = 256;
        public const int Height = 65;
        private const float MaxReferenceDistanceKm = 81.3f;
        private const float MinReferenceDistanceKm = 1.3f;
        private static readonly float ZenithMass = AirMass(90f);
        private static readonly float HorizonMass = AirMass(0f);
        private static readonly float[] AirMassRows = BuildAirMassRows();
        private static readonly double[] SolidAngleRowFractions = BuildSolidAngleRowFractions();
        private static readonly Vector2[] Bearings = BuildBearings();
        private static readonly SpectralBand[] LedBands = BuildBands(LampSpectralBands.LedB3);
        private static readonly SpectralBand[] SodiumBands = BuildBands(LampSpectralBands.HighPressureSodium);
        // Miasta mają zawsze LED; strefy biorą widmo z własnego pola LampSpectrum.
        private static readonly SpectralBand[] CityBands = LedBands;

        private static SpectralBand[] BandsFor(LampSpectrum lamp) =>
            lamp == LampSpectrum.Led4100K ? LedBands : SodiumBands;

        public struct Sample
        {
            internal Vector3 CityXyz;
            internal Vector3 ZoneXyz;
            internal Vector3 FullZoneXyz;

            public Vector3 Xyz(float zonePreset) =>
                CityXyz + (zonePreset < 0f ? ZoneXyz : FullZoneXyz * zonePreset);
        }

        public static void Fill(SimulationScenario scenario, Vector2 observerKm, in GlowModelParameters p, Sample[] samples)
        {
            Array.Clear(samples, 0, samples.Length);
            var patches = new List<Patch>();
            foreach (var city in scenario.Cities)
            {
                // Umowny obszar zabudowany o gęstości 3000 mieszkańców / km².
                float radiusKm = Mathf.Sqrt(city.Population / (3000f * Mathf.PI));
                Vector2 offset = city.PositionKm - observerKm;
                float r = p.C * GlowModel.CityEmission(city, p) * GlowModel.Kernel(offset.sqrMagnitude, p);
                AddSource(patches, offset, radiusKm, r, null, CityBands);
            }
            foreach (var zone in scenario.Zones)
            {
                float radiusKm = Mathf.Sqrt(zone.IlluminatedAreaKm2 / Mathf.PI);
                Vector2 offset = zone.PositionKm - observerKm;
                float fullR = p.C * p.GammaFor(zone.LightingType) * (zone.IlluminatedAreaKm2 / p.ARefKm2)
                    * GlowModel.Kernel(offset.sqrMagnitude, p);
                AddSource(patches, offset, radiusKm, fullR, zone.Emission, BandsFor(zone.LampSpectrum));
            }

            int maxBands = Mathf.Max(LedBands.Length, SodiumBands.Length);
            var opticalDepths = new float[maxBands];
            var rowWeights = new Vector3[maxBands];
            foreach (var patch in patches)
            {
                var bands = patch.Bands;
                float zenithY = 0f;
                for (int b = 0; b < bands.Length; b++)
                {
                    var band = bands[b];
                    opticalDepths[b] = band.ExtinctionPerKm * patch.DistanceKm;
                    zenithY += band.Xyz.y * band.Phase(0f) * VerticalFactor(ZenithMass, opticalDepths[b]);
                }

                // Jeden mnożnik na widmo. Suma Y w zenicie zachowuje wkład z mapy.
                float calibration = patch.ZenithR / zenithY;
                for (int y = 0; y < Height; y++)
                {
                    float elevation = y * (0.5f * Mathf.PI / (Height - 1));
                    float horizontal = y == Height - 1 ? 0f : Mathf.Cos(elevation);
                    for (int b = 0; b < bands.Length; b++)
                        rowWeights[b] = bands[b].Xyz * (calibration * VerticalFactor(AirMassRows[y], opticalDepths[b]));

                    int row = y * Width;
                    for (int x = 0; x < Width; x++)
                    {
                        float cosine = horizontal * Vector2.Dot(Bearings[x], patch.Bearing);
                        Vector3 xyz = Vector3.zero;
                        for (int b = 0; b < bands.Length; b++)
                            xyz += rowWeights[b] * bands[b].Phase(cosine);

                        ref var sample = ref samples[row + x];
                        if (patch.ZoneEmission is float emission)
                        {
                            sample.ZoneXyz += xyz * emission;
                            sample.FullZoneXyz += xyz;
                        }
                        else
                        {
                            sample.CityXyz += xyz;
                        }
                    }
                }
            }
        }

        public static float MeanLuminance(Sample[] samples, float zonePreset)
        {
            double sum = 0;
            for (int y = 0; y < Height; y++)
            {
                double row = 0;
                for (int x = 0; x < Width; x++)
                    row += samples[y * Width + x].Xyz(zonePreset).y;
                sum += row * SolidAngleRowFractions[y];
            }
            return (float)(sum / Width);
        }

        private static void AddSource(List<Patch> patches, Vector2 offset, float radiusKm, float zenithR, float? zoneEmission,
            SpectralBand[] bands)
        {
            if (zenithR == 0f) return;
            float distanceKm = offset.magnitude;
            float centerWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(radiusKm, radiusKm * 3f, distanceKm));
            if (centerWeight > 0f) patches.Add(new Patch(offset, zenithR * centerWeight, zoneEmission, bands));
            if (centerWeight >= 1f) return;

            const int count = 8;
            float sampleRadius = radiusKm * 0.70710678f;
            float sampleR = zenithR * ((1f - centerWeight) / count);
            for (int i = 0; i < count; i++)
            {
                Vector2 position = offset + Bearings[i * Width / count] * sampleRadius;
                patches.Add(new Patch(position, sampleR, zoneEmission, bands));
            }
        }

        private readonly struct Patch
        {
            public readonly Vector2 Bearing;
            public readonly float DistanceKm;
            public readonly float ZenithR;
            public readonly float? ZoneEmission;
            public readonly SpectralBand[] Bands;

            public Patch(Vector2 offset, float zenithR, float? zoneEmission, SpectralBand[] bands)
            {
                Bands = bands;
                float distanceKm = offset.magnitude;
                float bearingWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distanceKm / 0.2f));
                Bearing = distanceKm > 0f ? offset / distanceKm * bearingWeight : Vector2.zero;
                DistanceKm = Mathf.Clamp(distanceKm, MinReferenceDistanceKm, MaxReferenceDistanceKm);
                ZenithR = zenithR;
                ZoneEmission = zoneEmission;
            }
        }

        private static float VerticalFactor(float mass, float opticalDepth) =>
            mass / HorizonMass * RelativeExponential(opticalDepth * (1f - mass / HorizonMass));

        private static float RelativeExponential(float x) => x < 0.001f
            ? 1f + x * (0.5f + x / 6f)
            : (Mathf.Exp(x) - 1f) / x;

        private readonly struct SpectralBand
        {
            private readonly float phaseBase;
            private readonly float twiceAsymmetry;
            private readonly float phaseScale;
            public readonly float ExtinctionPerKm;
            public readonly Vector3 Xyz;

            public SpectralBand(float wavelengthNm, Vector3 xyz)
            {
                // Równania 2-5 Kocifaja, Bará i Falchiego (2022) z przybliżeniem widmowym.
                const float aerosolAsymmetry = 0.6f;
                float wavelengthRatio = 550f / wavelengthNm;
                float aerosol = 0.088f * Mathf.Pow(wavelengthRatio, 1.3f);
                float rayleigh = 0.10f * Mathf.Pow(wavelengthRatio, 4f);
                float g = 0.33f + 0.15f * aerosol
                    + 0.9f * Mathf.Pow(aerosol, 0.51f) * aerosolAsymmetry
                    + 1.3f * Mathf.Pow(aerosol, 1.85f) * aerosolAsymmetry * aerosolAsymmetry;
                ExtinctionPerKm = aerosol / 2.2f + rayleigh / 8f;
                phaseBase = 1f + g * g;
                twiceAsymmetry = 2f * g;
                // Licznik HG razy (1-g)^2/(1+g). Wspólny czynnik 1/(4π) znosi się w kalibracji.
                phaseScale = (1f - g) * (1f - g) * (1f - g);
                Xyz = xyz;
            }

            public float Phase(float cosine)
            {
                float denominator = phaseBase - twiceAsymmetry * cosine;
                return phaseScale / (denominator * Mathf.Sqrt(denominator));
            }
        }

        private static SpectralBand[] BuildBands((float WavelengthNm, Vector3 Xyz)[] lamp)
        {
            var bands = new SpectralBand[lamp.Length];
            for (int i = 0; i < bands.Length; i++)
                bands[i] = new SpectralBand(lamp[i].WavelengthNm, lamp[i].Xyz);
            return bands;
        }

        // Kasten i Young (1989), skończona masa optyczna przy horyzoncie.
        private static float AirMass(float elevationDeg) => 1f /
            (Mathf.Sin(elevationDeg * Mathf.Deg2Rad) + 0.50572f * Mathf.Pow(elevationDeg + 6.07995f, -1.6364f));

        private static float[] BuildAirMassRows()
        {
            var rows = new float[Height];
            for (int y = 0; y < Height; y++) rows[y] = AirMass(y * (90f / (Height - 1)));
            return rows;
        }

        private static double[] BuildSolidAngleRowFractions()
        {
            var rows = new double[Height];
            double step = (Math.PI / 2) / (Height - 1);
            for (int y = 0; y < Height; y++)
            {
                double lower = Math.Max(0, (y - 0.5) * step);
                double upper = Math.Min(Math.PI / 2, (y + 0.5) * step);
                rows[y] = Math.Sin(upper) - Math.Sin(lower);
            }
            return rows;
        }

        private static Vector2[] BuildBearings()
        {
            var bearings = new Vector2[Width];
            for (int x = 0; x < Width; x++)
            {
                float azimuth = x * (2f * Mathf.PI / Width);
                bearings[x] = new Vector2(Mathf.Sin(azimuth), Mathf.Cos(azimuth));
            }
            return bearings;
        }
    }
}
