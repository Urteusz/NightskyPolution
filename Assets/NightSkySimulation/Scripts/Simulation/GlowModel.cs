using System;
using System.Collections.Generic;
using NightSkySimulation.Model;
using UnityEngine;

namespace NightSkySimulation.Simulation
{
    // obliczenia poswiaty w jednym punkcie mapy
    public static class GlowModel
    {
        //siła miasta z populacji i emisji.
        public static float CityEmission(CityData city, in GlowModelParameters p) =>
            (city.Population / p.PRef) * city.Emission;
        // Qs = gamma * s * (A/Aref) * f. GammaFor uwzględnia już s.
        public static float ZoneEmission(IndustrialZoneData zone, in GlowModelParameters p) =>
            p.GammaFor(zone.LightingType) * (zone.IlluminatedAreaKm2 / p.ARefKm2) * zone.Emission;
        // Wpływ maleje z odległością. Dla d = 0 mamy K = 1.
        public static float Kernel(float distanceSqKm2, in GlowModelParameters p) =>
            Mathf.Pow(1f + distanceSqKm2 / (p.R0Km * p.R0Km), -p.Alpha / 2f);
        // Jedynka to naturalne tło. Mniejsze mu oznacza jaśniejsze niebo.
        public static float Magnitude(float r, in GlowModelParameters p) =>
            p.Mu0 - 2.5f * Mathf.Log10(1f + r);
        public static GlowSample Evaluate(IReadOnlyList<CityData> cities,
            IReadOnlyList<IndustrialZoneData> zones, Vector2 pointKm, in GlowModelParameters p)
        {
            if (cities == null) throw new ArgumentNullException(nameof(cities));
            if (zones == null) throw new ArgumentNullException(nameof(zones));
            // osobno sumujemy wpływ miast i stref.
            float rm = 0f;
            float rs = 0f;
            for (int i = 0; i < cities.Count; i++)
            {
                var city = cities[i];
                // kwad odległości w km kwad potrzebny we wzorze K(d).
                float distanceSqKm2 = (pointKm - city.PositionKm).sqrMagnitude;
                rm += CityEmission(city, p) * Kernel(distanceSqKm2, p);
            }
            for (int i = 0; i < zones.Count; i++)
            {
                var zone = zones[i];
                float distanceSqKm2 = (pointKm - zone.PositionKm).sqrMagnitude;
                rs += ZoneEmission(zone, p) * Kernel(distanceSqKm2, p);
            }
            // wspolczynnik kalibracji mnożymy przez gotowe sumy
            rm *= p.C;
            rs *= p.C;
            // Najpierw R = Rm + Rs, potem przeliczenie na mu.
            return new GlowSample(rm, rs, Magnitude(rm + rs, p));
        }
        public static GlowSample Evaluate(SimulationScenario scenario, Vector2 pointKm, in GlowModelParameters p)
        {
            if (scenario == null) throw new ArgumentNullException(nameof(scenario));
            return Evaluate(scenario.Cities, scenario.Zones, pointKm, p);
        }
    }
}
