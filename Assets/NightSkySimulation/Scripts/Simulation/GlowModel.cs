using System;
using System.Collections.Generic;
using NightSkySimulation.Model;
using UnityEngine;

namespace NightSkySimulation.Simulation
{
    // Poświata nieba w jednym punkcie mapy.
    public static class GlowModel
    {
        public static float CityEmission(CityData city, in GlowModelParameters p) =>
            (city.Population / p.PRef) * city.Emission;
        public static float ZoneEmission(IndustrialZoneData zone, in GlowModelParameters p) =>
            p.GammaFor(zone.LightingType) * (zone.IlluminatedAreaKm2 / p.ARefKm2) * zone.Emission;
        // K(0) = 1, dalej wpływ maleje z odległością.
        public static float Kernel(float distanceSqKm2, in GlowModelParameters p) =>
            Mathf.Pow(1f + distanceSqKm2 / (p.R0Km * p.R0Km), -p.Alpha / 2f);
        // Jedynka to naturalne tło; mniejsze μ oznacza jaśniejsze niebo.
        public static float Magnitude(float r, in GlowModelParameters p) =>
            p.Mu0 - 2.5f * Mathf.Log10(1f + r);
        public static GlowSample Evaluate(IReadOnlyList<CityData> cities,
            IReadOnlyList<IndustrialZoneData> zones, Vector2 pointKm, in GlowModelParameters p)
        {
            if (cities == null) throw new ArgumentNullException(nameof(cities));
            if (zones == null) throw new ArgumentNullException(nameof(zones));
            float rm = 0f;
            float rs = 0f;
            for (int i = 0; i < cities.Count; i++)
            {
                var city = cities[i];
                // Kernel bierze kwadrat odległości, więc obywa się bez pierwiastka.
                float distanceSqKm2 = (pointKm - city.PositionKm).sqrMagnitude;
                rm += CityEmission(city, p) * Kernel(distanceSqKm2, p);
            }
            for (int i = 0; i < zones.Count; i++)
            {
                var zone = zones[i];
                float distanceSqKm2 = (pointKm - zone.PositionKm).sqrMagnitude;
                rs += ZoneEmission(zone, p) * Kernel(distanceSqKm2, p);
            }
            rm *= p.C;
            rs *= p.C;
            return new GlowSample(rm, rs, Magnitude(rm + rs, p));
        }
        public static GlowSample Evaluate(SimulationScenario scenario, Vector2 pointKm, in GlowModelParameters p)
        {
            if (scenario == null) throw new ArgumentNullException(nameof(scenario));
            return Evaluate(scenario.Cities, scenario.Zones, pointKm, p);
        }
    }
}
