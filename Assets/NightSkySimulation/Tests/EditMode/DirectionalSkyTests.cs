using NightSkySimulation.Model;
using NightSkySimulation.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace NightSkySimulation.Tests.EditMode
{
    public sealed class DirectionalSkyTests
    {
        private SimulationScenario scenario;
        private readonly DirectionalSky.Sample[] field =
            new DirectionalSky.Sample[DirectionalSky.Width * DirectionalSky.Height];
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
            int midElevation = ((DirectionalSky.Height - 1) / 2) * DirectionalSky.Width;
            Vector3 zenith = field[field.Length - 1].Xyz(0f);
            Vector3 towardCity = field[midElevation].Xyz(0f);
            Assert.AreEqual(290.0485f, field[0].Xyz(0f).y / zenith.y, 0.02f);
            Assert.AreEqual(4.932232f, towardCity.y / zenith.y, 0.001f);
            Assert.AreEqual(0.717268f, field[midElevation + DirectionalSky.Width / 2].Xyz(0f).y / zenith.y, 0.001f);
            Assert.AreEqual(0.679438f, zenith.z / zenith.y, 0.001f);
            Assert.AreEqual(0.726438f, towardCity.z / towardCity.y, 0.001f);
            Assert.AreEqual(6.897562f, DirectionalSky.MeanLuminance(field, 0f), 0.001f);

            Assert.IsTrue(scenario.TryUpdateCity(0, new Vector2(15f, 0f), 1f, CityData.DefaultPopulation));
            DirectionalSky.Fill(scenario, Vector2.zero, Parameters, field);
            Assert.AreEqual(290.0485f, field[DirectionalSky.Width / 4].Xyz(0f).y / zenith.y, 0.02f);
            Assert.AreEqual(6.897562f, DirectionalSky.MeanLuminance(field, 0f), 0.001f);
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
                Vector3 cities = field[i].Xyz(0f);
                Vector3 full = field[i].Xyz(1f);
                Vector3 configured = field[i].Xyz(-1f);
                Assert.IsTrue(cities.y >= 0f && !float.IsInfinity(cities.y));
                Assert.That((configured - Vector3.Lerp(cities, full, 0.5f)).magnitude, Is.LessThan(0.001f));
                Assert.That((configured - field[i].Xyz(0.5f)).magnitude, Is.LessThan(0.001f));
                if (i < field.Length - DirectionalSky.Width) continue;
                Assert.AreEqual(map.Rm, cities.y, 0.0001f);
                Assert.AreEqual(map.R, configured.y, 0.0001f);
            }

            Vector3 cityZenith = field[field.Length - 1].Xyz(0f);
            Vector3 zoneZenith = field[field.Length - 1].Xyz(1f) - cityZenith;
            Assert.Less(zoneZenith.z / zoneZenith.y, 0.5f * cityZenith.z / cityZenith.y);

            float meanA = DirectionalSky.MeanLuminance(field, 0f);
            float meanB = DirectionalSky.MeanLuminance(field, 1f);
            Assert.Greater(meanB, meanA);
            Assert.AreEqual((meanA + meanB) / 2f, DirectionalSky.MeanLuminance(field, 0.5f), 0.0001f);
            Assert.AreEqual(DirectionalSky.MeanLuminance(field, 0.5f),
                DirectionalSky.MeanLuminance(field, -1f), 0.0001f);

            Assert.IsTrue(scenario.TryRemoveCity(0));
            Assert.IsTrue(scenario.TryRemoveZone(0));
            DirectionalSky.Fill(scenario, Vector2.zero, Parameters, field);
            foreach (var sample in field) Assert.AreEqual(Vector3.zero, sample.Xyz(-1f));
            Assert.AreEqual(0f, DirectionalSky.MeanLuminance(field, -1f));
        }

        [Test]
        public void ZoneLampChangesColourButNotZenithR()
        {
            Assert.IsTrue(scenario.TryAddZone(new Vector2(10f, 0f), 1f));
            DirectionalSky.Fill(scenario, Vector2.zero, Parameters, field);
            Vector3 sodium = field[field.Length - 1].Xyz(1f);

            var zone = scenario.Zones[0];
            Assert.IsTrue(scenario.TryUpdateZone(0, zone.PositionKm, zone.Emission, zone.IlluminatedAreaKm2,
                zone.LightingType, LampSpectrum.Led4100K));
            Assert.AreEqual(LampSpectrum.Led4100K, scenario.Zones[0].LampSpectrum);
            DirectionalSky.Fill(scenario, Vector2.zero, Parameters, field);
            Vector3 led = field[field.Length - 1].Xyz(1f);

            Assert.AreEqual(GlowModel.Evaluate(scenario, Vector2.zero, Parameters).Rs, led.y, 0.0001f);
            Assert.AreEqual(sodium.y, led.y, 0.0001f);
            Assert.Greater(led.z / led.y, 3f * sodium.z / sodium.y);
        }
    }
}
