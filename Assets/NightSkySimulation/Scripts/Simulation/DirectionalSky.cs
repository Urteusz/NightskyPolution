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
        // Bezchmurne niebo, 550 nm. Równania 2–5, Kocifaj, Bará i Falchi (2022).
        private const float AerosolDepth = 0.088f;
        private const float AerosolAsymmetry = 0.6f;
        private const float ExtinctionPerKm = AerosolDepth / 2.2f + 0.10f / 8f;
        private static readonly float Asymmetry = 0.33f + 0.15f * AerosolDepth
            + 0.9f * Mathf.Pow(AerosolDepth, 0.51f) * AerosolAsymmetry
            + 1.3f * Mathf.Pow(AerosolDepth, 1.85f) * AerosolAsymmetry * AerosolAsymmetry;
        private static readonly float ZenithMass = AirMass(90f);
        private static readonly float HorizonMass = AirMass(0f);
        private static readonly float[] AirMassRows = BuildAirMassRows();
        private static readonly Vector2[] Bearings = BuildBearings();

        // G to bieżąca emisja stref, B to wkład stref przy f = 1. R zawiera miasta.
        public static void Fill(SimulationScenario scenario, Vector2 observerKm, in GlowModelParameters p, Color[] pixels)
        {
            System.Array.Clear(pixels, 0, pixels.Length);
            var patches = new List<Patch>();
            foreach (var city in scenario.Cities)
            {
                // Umowny obszar zabudowany o gęstości 3000 mieszkańców / km².
                float radiusKm = Mathf.Sqrt(city.Population / (3000f * Mathf.PI));
                float r = p.C * GlowModel.CityEmission(city, p) * GlowModel.Kernel((city.PositionKm - observerKm).sqrMagnitude, p);
                AddSource(patches, city.PositionKm - observerKm, radiusKm, new Color(r, 0f, 0f, 0f));
            }
            foreach (var zone in scenario.Zones)
            {
                float radiusKm = Mathf.Sqrt(zone.IlluminatedAreaKm2 / Mathf.PI);
                Vector2 offset = zone.PositionKm - observerKm;
                float fullR = p.C * p.GammaFor(zone.LightingType) * (zone.IlluminatedAreaKm2 / p.ARefKm2)
                    * GlowModel.Kernel(offset.sqrMagnitude, p);
                AddSource(patches, offset, radiusKm, new Color(0f, fullR * zone.Emission, fullR, 0f));
            }

            foreach (var patch in patches)
            {
                for (int y = 0; y < Height; y++)
                {
                    float elevation = y * (0.5f * Mathf.PI / (Height - 1));
                    float horizontal = y == Height - 1 ? 0f : Mathf.Cos(elevation);
                    float verticalFactor = patch.VerticalFactor(AirMassRows[y]);
                    int row = y * Width;
                    for (int x = 0; x < Width; x++)
                    {
                        float cosine = horizontal * Vector2.Dot(Bearings[x], patch.Bearing);
                        pixels[row + x] += patch.Zenith * (verticalFactor * PhaseRatio(cosine));
                    }
                }
            }
        }

        private static void AddSource(List<Patch> patches, Vector2 offset, float radiusKm, Color zenith)
        {
            if (zenith.r == 0f && zenith.b == 0f) return;
            float distanceKm = offset.magnitude;
            float centerWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(radiusKm, radiusKm * 3f, distanceKm));
            if (centerWeight > 0f) patches.Add(new Patch(offset, zenith * centerWeight));
            if (centerWeight >= 1f) return;

            const int count = 8;
            float sampleRadius = radiusKm * 0.70710678f;
            Color sample = zenith * ((1f - centerWeight) / count);
            for (int i = 0; i < count; i++)
            {
                Vector2 position = offset + Bearings[i * Width / count] * sampleRadius;
                patches.Add(new Patch(position, sample));
            }
        }

        private readonly struct Patch
        {
            private readonly float opticalDepth;
            private readonly float zenithFactor;
            public readonly Vector2 Bearing;
            public readonly Color Zenith;

            public Patch(Vector2 offset, Color zenith)
            {
                float distanceKm = offset.magnitude;
                float bearingWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distanceKm / 0.2f));
                Bearing = distanceKm > 0f ? offset / distanceKm * bearingWeight : Vector2.zero;
                Zenith = zenith;
                opticalDepth = ExtinctionPerKm * Mathf.Clamp(distanceKm, MinReferenceDistanceKm, MaxReferenceDistanceKm);
                zenithFactor = ZenithMass * RelativeExponential(opticalDepth * (1f - ZenithMass / HorizonMass));
            }

            public float VerticalFactor(float mass) =>
                mass * RelativeExponential(opticalDepth * (1f - mass / HorizonMass)) / zenithFactor;
        }

        private static float RelativeExponential(float x) => x < 0.001f
            ? 1f + x * (0.5f + x / 6f)
            : (Mathf.Exp(x) - 1f) / x;

        private static float PhaseRatio(float cosine)
        {
            float baseValue = 1f + Asymmetry * Asymmetry;
            float ratio = baseValue / (baseValue - 2f * Asymmetry * cosine);
            return ratio * Mathf.Sqrt(ratio);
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
