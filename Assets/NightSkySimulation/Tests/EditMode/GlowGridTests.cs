using NightSkySimulation.Model;
using NightSkySimulation.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace NightSkySimulation.Tests.EditMode
{
    public sealed class GlowGridTests
    {
        private static readonly GlowModelParameters P = GlowModelParameters.Default;
        private static readonly CityData[] Cities = { new CityData("m1", "Miasto", new Vector2(10f, -20f), 1f, 100000) };
        private static readonly IndustrialZoneData[] Zones = { new IndustrialZoneData("s1", "Strefa", new Vector2(30f, 5f), 1f, 2f) };

        [Test]
        public void PointKm_Corners()
        {
            Assert.AreEqual(new Vector2(-75, -75), GlowGrid.PointKm(0, 0));
            Assert.AreEqual(new Vector2(75, 75), GlowGrid.PointKm(150, 150));
            Assert.AreEqual(Vector2.zero, GlowGrid.PointKm(75, 75));
        }

        [Test]
        public void Sample_EqualsEvaluate()
        {
            var grid = GlowGrid.Compute(Cities, Zones, P);
            Assert.AreEqual(GlowGrid.Size * GlowGrid.Size, grid.Rm.Count);
            Assert.AreEqual(GlowGrid.Size * GlowGrid.Size, grid.Rs.Count);
            foreach (var (i, j) in new[] { (0, 0), (75, 75), (150, 0), (12, 140) })
            {
                var expected = GlowModel.Evaluate(Cities, Zones, GlowGrid.PointKm(i, j), P);
                var actual = grid.Sample(i, j);
                Assert.AreEqual(expected.Rm, actual.Rm, 1e-6f);
                Assert.AreEqual(expected.Rs, actual.Rs, 1e-6f);
                Assert.AreEqual(expected.Mu, actual.Mu, 1e-6f);
            }
        }

        [Test]
        public void MaxR_AtCitySource()
        {
            var grid = GlowGrid.Compute(Cities, new IndustrialZoneData[0], P);
            int best = 0;
            for (int k = 1; k < grid.Rm.Count; k++)
                if (grid.Rm[k] > grid.Rm[best]) best = k;
            Assert.AreEqual(new Vector2(10f, -20f), GlowGrid.PointKm(best % GlowGrid.Size, best / GlowGrid.Size));
        }
    }
}
