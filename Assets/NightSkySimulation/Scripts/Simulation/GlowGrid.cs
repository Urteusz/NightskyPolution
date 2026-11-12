using System;
using System.Collections.Generic;
using NightSkySimulation.Model;
using UnityEngine;

namespace NightSkySimulation.Simulation
{
    /// <summary>Glow model evaluated on the 151 × 151 map grid; index j * Size + i.</summary>
    public sealed class GlowGrid
    {
        public const int Size = 151;
        public const float StepKm = 1f;

        private readonly float[] rm;
        private readonly float[] rs;

        public GlowModelParameters Parameters { get; }
        public IReadOnlyList<float> Rm => rm;
        public IReadOnlyList<float> Rs => rs;

        private GlowGrid(float[] rm, float[] rs, in GlowModelParameters p)
        {
            this.rm = rm;
            this.rs = rs;
            Parameters = p;
        }

        public static Vector2 PointKm(int i, int j) => new Vector2(
            SimulationScenario.MinCoordinateKm + i * StepKm,
            SimulationScenario.MinCoordinateKm + j * StepKm);

        public static GlowGrid Compute(IReadOnlyList<CityData> cities,
            IReadOnlyList<IndustrialZoneData> zones, in GlowModelParameters p)
        {
            var rm = new float[Size * Size];
            var rs = new float[Size * Size];
            for (int j = 0; j < Size; j++)
            for (int i = 0; i < Size; i++)
            {
                var sample = GlowModel.Evaluate(cities, zones, PointKm(i, j), p);
                rm[j * Size + i] = sample.Rm;
                rs[j * Size + i] = sample.Rs;
            }
            return new GlowGrid(rm, rs, p);
        }

        public static GlowGrid Compute(SimulationScenario scenario, in GlowModelParameters p)
        {
            if (scenario == null) throw new ArgumentNullException(nameof(scenario));
            return Compute(scenario.Cities, scenario.Zones, p);
        }

        public GlowSample Sample(int i, int j)
        {
            int index = j * Size + i;
            var p = Parameters;
            return new GlowSample(rm[index], rs[index], GlowModel.Magnitude(rm[index] + rs[index], p));
        }
    }
}
