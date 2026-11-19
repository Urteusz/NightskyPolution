using NightSkySimulation.Model;
using NightSkySimulation.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace NightSkySimulation.Tests.EditMode
{
    public sealed class DirectionalSkyTests
    {
        private SimulationScenario scenario;
        private readonly Color[] field = new Color[DirectionalSky.Width * DirectionalSky.Height];
        private static readonly GlowModelParameters Parameters = GlowModelParameters.Default;

        [SetUp]
        public void SetUp() => scenario = ScriptableObject.CreateInstance<SimulationScenario>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(scenario);

        [Test]
        public void CityAt15Km_MatchesReferenceProfileAndRotatesWithCity()
        {
            Assert.IsTrue(scenario.TryAddCity(new Vector2(0f, 15f)));
            DirectionalSky.Fill(scenario, Vector2.zero, Parameters, field);
            float zenith = field[64 * DirectionalSky.Width].r;
            Assert.AreEqual(291.9571f, field[0].r / zenith, 0.02f);
            Assert.AreEqual(4.967897f, field[32 * DirectionalSky.Width].r / zenith, 0.001f);
            Assert.AreEqual(0.715576f, field[32 * DirectionalSky.Width + DirectionalSky.Width / 2].r / zenith, 0.001f);

            Assert.IsTrue(scenario.TryUpdateCity(0, new Vector2(15f, 0f), 1f, CityData.DefaultPopulation));
            DirectionalSky.Fill(scenario, Vector2.zero, Parameters, field);
            Assert.AreEqual(291.9571f, field[DirectionalSky.Width / 4].r / zenith, 0.02f);
        }

        [Test]
        public void ZenithMatchesMapAndHalfEmissionScalesZonesInEveryDirection()
        {
            Assert.IsTrue(scenario.TryAddCity(Vector2.zero));
            Assert.IsTrue(scenario.TryAddZone(new Vector2(1f, 2f), 0.5f));
            DirectionalSky.Fill(scenario, Vector2.zero, Parameters, field);
            GlowSample map = GlowModel.Evaluate(scenario, Vector2.zero, Parameters);
            for (int i = 0; i < field.Length; i++)
            {
                Color value = field[i];
                Assert.IsTrue(value.r >= 0f && !float.IsInfinity(value.r));
                Assert.AreEqual(0.5f * value.b, value.g, 0.0001f);
                if (i < field.Length - DirectionalSky.Width) continue;
                Assert.AreEqual(map.Rm, value.r, 0.0001f);
                Assert.AreEqual(map.Rs, value.g, 0.0001f);
            }

            Assert.IsTrue(scenario.TryRemoveCity(0));
            Assert.IsTrue(scenario.TryRemoveZone(0));
            DirectionalSky.Fill(scenario, Vector2.zero, Parameters, field);
            foreach (Color value in field) Assert.AreEqual(Color.clear, value);
        }
    }
}
