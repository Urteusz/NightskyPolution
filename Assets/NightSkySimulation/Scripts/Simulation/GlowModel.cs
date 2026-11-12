using System;
using System.Collections.Generic;
using NightSkySimulation.Model;
using UnityEngine;

namespace NightSkySimulation.Simulation
{
    /// <summary>Point evaluation of the project glow model. Input ranges are owned by ScenarioValidator.</summary>
    public static class GlowModel
    {
        public static float CityEmission(CityData city, in GlowModelParameters p) =>
            (city.Population / p.PRef) * city.Emission;

        public static float ZoneEmission(IndustrialZoneData zone, in GlowModelParameters p) =>
            p.GammaFor(zone.LightingType) * (zone.IlluminatedAreaKm2 / p.ARefKm2) * zone.Emission;

        public static float Kernel(float distanceSqKm2, in GlowModelParameters p) =>
            // Shared model formula: softened power law [1 + d²/r0²]^(-alpha/2).
            Mathf.Pow(1f + distanceSqKm2 / (p.R0Km * p.R0Km), -p.Alpha / 2f);

        public static float Magnitude(float r, in GlowModelParameters p) =>
            // Shared magnitude formula: 2.5 converts a base-10 brightness ratio to magnitudes.
            p.Mu0 - 2.5f * Mathf.Log10(1f + r);

        public static GlowSample Evaluate(IReadOnlyList<CityData> cities,
            IReadOnlyList<IndustrialZoneData> zones, Vector2 pointKm, in GlowModelParameters p)
        {
            if (cities == null) throw new ArgumentNullException(nameof(cities));
            if (zones == null) throw new ArgumentNullException(nameof(zones));

            // Additive identities for the independent city and zone contributions.
            float rm = 0f;
            float rs = 0f;
            for (int i = 0; i < cities.Count; i++)
            {
                var city = cities[i];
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
