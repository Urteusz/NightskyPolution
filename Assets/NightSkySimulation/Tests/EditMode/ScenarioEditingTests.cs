using NightSkySimulation.Model;
using NightSkySimulation.Simulation;
using NightSkySimulation.Validation;
using NUnit.Framework;
using UnityEngine;

namespace NightSkySimulation.Tests.EditMode
{
    public sealed class ScenarioEditingTests
    {
        private SimulationScenario scenario;

        [SetUp]
        public void SetUp()
        {
            scenario = ScriptableObject.CreateInstance<SimulationScenario>();
            JsonUtility.FromJsonOverwrite(@"{
                ""cities"": [{""id"":""m1"",""displayName"":""Miasto"",""positionKm"":{""x"":3,""y"":-4},""emission"":0.5,""population"":100000}],
                ""zones"": [
                    {""id"":""s1"",""displayName"":""Strefa 1"",""positionKm"":{""x"":12,""y"":5},""emission"":1,""illuminatedAreaKm2"":2,""lightingType"":0},
                    {""id"":""s2"",""displayName"":""Strefa 2"",""positionKm"":{""x"":-20,""y"":15},""emission"":0.5,""illuminatedAreaKm2"":1,""lightingType"":1}
                ]
            }", scenario);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(scenario);

        [Test]
        public void UpdateCity_PreservesIdentityAndChangesAllEditableFields()
        {
            Assert.IsTrue(scenario.TryUpdateCity(0, new Vector2(-75f, 75f), 0.25f, 150000));
            var city = scenario.Cities[0];
            Assert.AreEqual("m1", city.Id);
            Assert.AreEqual("Miasto", city.DisplayName);
            Assert.AreEqual(new Vector2(-75f, 75f), city.PositionKm);
            Assert.AreEqual(0.25f, city.Emission);
            Assert.AreEqual(150000, city.Population);
        }

        [Test]
        public void UpdateCity_InvalidEditDoesNotPartiallyChangeSource()
        {
            var original = scenario.Cities[0];
            Assert.IsFalse(scenario.TryUpdateCity(0, Vector2.zero, 0f, CityData.MinPopulation - 1));
            Assert.IsFalse(scenario.TryUpdateCity(0, new Vector2(float.NaN, 0f), 1f, 100000));
            Assert.IsFalse(scenario.TryUpdateCity(0, new Vector2(76f, 0f), 1f, 100000));
            Assert.IsFalse(scenario.TryUpdateCity(-1, Vector2.zero, 1f, 100000));
            Assert.AreSame(original, scenario.Cities[0]);
        }

        [Test]
        public void UpdateZone_PreservesIdentityAndChangesAllEditableFields()
        {
            Assert.IsTrue(scenario.TryUpdateZone(0, new Vector2(5f, 10f), 0.25f, 3f, ZoneLightingType.Conventional));
            var zone = scenario.Zones[0];
            Assert.AreEqual("s1", zone.Id);
            Assert.AreEqual("Strefa 1", zone.DisplayName);
            Assert.AreEqual(new Vector2(5f, 10f), zone.PositionKm);
            Assert.AreEqual(0.25f, zone.Emission);
            Assert.AreEqual(3f, zone.IlluminatedAreaKm2);
            Assert.AreEqual(ZoneLightingType.Conventional, zone.LightingType);
        }

        [Test]
        public void UpdateZone_RejectsInvalidAreaEmissionAndType()
        {
            var original = scenario.Zones[0];
            Assert.IsFalse(scenario.TryUpdateZone(0, Vector2.zero, 1f, float.PositiveInfinity, ZoneLightingType.IndustrialAverage));
            Assert.IsFalse(scenario.TryUpdateZone(0, Vector2.zero, -0.1f, 1f, ZoneLightingType.IndustrialAverage));
            Assert.IsFalse(scenario.TryUpdateZone(0, Vector2.zero, 1f, 1f, (ZoneLightingType)99));
            Assert.IsFalse(scenario.TryUpdateZone(0, Vector2.zero, 1f, 0f, ZoneLightingType.IndustrialAverage));
            Assert.AreSame(original, scenario.Zones[0]);
        }

        [Test]
        public void AddAndRemoveCity_ChangesOnlyCityGlowAndWorksAfterRemovingLastSource()
        {
            var point = new Vector2(4f, -10f);
            var parameters = GlowModelParameters.Default;
            Assert.IsTrue(scenario.TrySetZoneEmission(0.5f));
            var before = GlowModel.Evaluate(scenario, point, parameters);

            Assert.IsFalse(scenario.TryAddCity(new Vector2(76f, 0f)));
            Assert.IsTrue(scenario.TryAddCity(point));
            var city = scenario.Cities[1];
            Assert.AreEqual(point, city.PositionKm);
            Assert.AreEqual(CityData.DefaultPopulation, city.Population);
            Assert.AreEqual(1f, city.Emission);
            var after = GlowModel.Evaluate(scenario, point, parameters);
            Assert.Greater(after.Rm, before.Rm);
            Assert.AreEqual(before.Rs, after.Rs);

            Assert.IsTrue(scenario.TryRemoveCity(0));
            Assert.IsTrue(scenario.TryAddCity(point));
            Assert.AreNotEqual(city.DisplayName, scenario.Cities[1].DisplayName);
            Assert.IsEmpty(ScenarioValidator.Validate(scenario));
            Assert.IsTrue(scenario.TryRemoveCity(1));
            Assert.IsTrue(scenario.TryRemoveCity(0));
            Assert.IsFalse(scenario.TryRemoveCity(0));
            Assert.AreEqual(0f, GlowModel.Evaluate(scenario, point, parameters).Rm);
            Assert.IsTrue(scenario.TryRemoveZone(1));
            Assert.IsTrue(scenario.TryRemoveZone(0));
            Assert.IsTrue(scenario.TryAddCity(point));
            Assert.AreEqual("Miasto 1", scenario.Cities[0].DisplayName);
        }

        [Test]
        public void AddZonesToRuntimeCopy_UpdatesGlowAndPreservesOriginal()
        {
            var copy = Object.Instantiate(scenario);
            try
            {
                var point = new Vector2(5f, 10f);
                var parameters = GlowModelParameters.Default;
                var before = GlowModel.Evaluate(copy, point, parameters);

                Assert.IsTrue(copy.TryAddZone(point, 0f));
                Assert.AreEqual(before.Rs, GlowModel.Evaluate(copy, point, parameters).Rs);
                Assert.IsTrue(copy.TryAddZone(point, 0.5f));
                var after = GlowModel.Evaluate(copy, point, parameters);

                Assert.AreEqual(2, scenario.Zones.Count);
                Assert.AreEqual(4, copy.Zones.Count);
                Assert.AreNotEqual(copy.Zones[2].Id, copy.Zones[3].Id);
                Assert.IsEmpty(ScenarioValidator.Validate(copy));
                Assert.AreEqual(before.Rm, after.Rm);
                Assert.Greater(after.Rs, before.Rs);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void RemoveZonesFromRuntimeCopy_RemovesTheirGlowAndPreservesOriginal()
        {
            var copy = Object.Instantiate(scenario);
            try
            {
                var point = copy.Zones[0].PositionKm;
                var parameters = GlowModelParameters.Default;
                var before = GlowModel.Evaluate(copy, point, parameters);
                var remainingZone = copy.Zones[1];

                Assert.IsTrue(copy.TryRemoveZone(0));
                Assert.AreSame(remainingZone, copy.Zones[0]);
                Assert.Less(GlowModel.Evaluate(copy, point, parameters).Rs, before.Rs);

                Assert.IsTrue(copy.TryRemoveZone(0));
                Assert.IsFalse(copy.TryRemoveZone(0));
                var after = GlowModel.Evaluate(copy, point, parameters);
                Assert.AreEqual(0f, after.Rs);
                Assert.AreEqual(before.Rm, after.Rm);
                Assert.AreEqual(2, scenario.Zones.Count);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        [TestCase(0f)]
        [TestCase(1f)]
        [TestCase(0.5f)]
        public void Presets_OnlyChangeZoneEmission(float emission)
        {
            var city = scenario.Cities[0];
            var originals = new[] { scenario.Zones[0], scenario.Zones[1] };
            Assert.IsTrue(scenario.TrySetZoneEmission(emission));
            Assert.AreSame(city, scenario.Cities[0]);
            for (int i = 0; i < originals.Length; i++)
            {
                Assert.AreEqual(emission, scenario.Zones[i].Emission);
                Assert.AreEqual(originals[i].Id, scenario.Zones[i].Id);
                Assert.AreEqual(originals[i].DisplayName, scenario.Zones[i].DisplayName);
                Assert.AreEqual(originals[i].PositionKm, scenario.Zones[i].PositionKm);
                Assert.AreEqual(originals[i].IlluminatedAreaKm2, scenario.Zones[i].IlluminatedAreaKm2);
                Assert.AreEqual(originals[i].LightingType, scenario.Zones[i].LightingType);
            }
        }

        [Test]
        public void PresetSwitching_HasNoCumulativeScalingAndProducesExpectedResults()
        {
            var p = GlowModelParameters.Default;
            scenario.TrySetZoneEmission(1f);
            var full = GlowModel.Evaluate(scenario, Vector2.zero, p);
            scenario.TrySetZoneEmission(0.5f);
            scenario.TrySetZoneEmission(0.5f);
            var half = GlowModel.Evaluate(scenario, Vector2.zero, p);
            Assert.AreEqual(full.Rs * 0.5f, half.Rs, 1e-6f);
            Assert.AreEqual(full.Rm, half.Rm);
            Assert.Greater(half.Mu, full.Mu);
            scenario.TrySetZoneEmission(0f);
            var off = GlowModel.Evaluate(scenario, Vector2.zero, p);
            Assert.AreEqual(0f, off.Rs);
            Assert.AreEqual(full.Rm, off.Rm);
            scenario.TrySetZoneEmission(1f);
            Assert.AreEqual(full.R, GlowModel.Evaluate(scenario, Vector2.zero, p).R);
        }

        [Test]
        public void InvalidPreset_DoesNotChangeAnyZone()
        {
            var first = scenario.Zones[0];
            var second = scenario.Zones[1];
            Assert.IsFalse(scenario.TrySetZoneEmission(float.NaN));
            Assert.IsFalse(scenario.TrySetZoneEmission(2f));
            Assert.AreSame(first, scenario.Zones[0]);
            Assert.AreSame(second, scenario.Zones[1]);
        }

        [Test]
        public void EditingRuntimeCopy_DoesNotModifyOriginalScenario()
        {
            var copy = Object.Instantiate(scenario);
            try
            {
                Assert.IsTrue(copy.TrySetZoneEmission(0f));
                Assert.IsTrue(copy.TryUpdateCity(0, Vector2.zero, 1f, 200000));
                Assert.AreEqual(1f, scenario.Zones[0].Emission);
                Assert.AreEqual(0.5f, scenario.Cities[0].Emission);
                Assert.AreEqual(100000, scenario.Cities[0].Population);
                Assert.AreEqual(new Vector2(3f, -4f), scenario.Cities[0].PositionKm);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }
    }
}
