using System;
using NightSkySimulation.Model;
using NightSkySimulation.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace NightSkySimulation.Tests.EditMode
{
    public sealed class GlowModelEvaluateTests
    {
        private static readonly GlowModelParameters P = GlowModelParameters.Default;
        private static readonly CityData[] NoCities = Array.Empty<CityData>();
        private static readonly IndustrialZoneData[] NoZones = Array.Empty<IndustrialZoneData>();

        private static CityData City(Vector2 position, int population = 77000) =>
            new CityData("m1", "Miasto", position, 1f, population);

        private static IndustrialZoneData Zone(float emission = 1f,
            ZoneLightingType type = ZoneLightingType.IndustrialAverage) =>
            new IndustrialZoneData("s1", "Strefa", Vector2.zero, emission, 2f, type);

        private static GlowSample SampleZone(IndustrialZoneData zone, in GlowModelParameters p) =>
            GlowModel.Evaluate(NoCities, new[] { zone }, Vector2.zero, p);

        [Test]
        public void Calibration_BoulderCentre() =>
            Assert.AreEqual(11.96f, GlowModel.Evaluate(new[] { City(Vector2.zero) }, NoZones, Vector2.zero, P).R, 0.05f);

        [Test]
        public void Calibration_DenverAt40km() =>
            Assert.AreEqual(1.018f,
                GlowModel.Evaluate(new[] { City(new Vector2(40f, 0f), 1300000) }, NoZones, Vector2.zero, P).R, 0.01f);

        [Test]
        public void ZoneOff_GivesZeroRs()
        {
            var cities = new[] { City(Vector2.zero) };
            var on = GlowModel.Evaluate(cities, new[] { Zone() }, Vector2.zero, P);
            var off = GlowModel.Evaluate(cities, new[] { Zone(0f) }, Vector2.zero, P);
            Assert.AreEqual(0f, off.Rs);
            Assert.AreEqual(on.Rm, off.Rm, 1e-6f);
        }

        [Test]
        public void ZoneHalf_GivesHalfRs()
        {
            float full = SampleZone(Zone(), P).Rs;
            Assert.AreEqual(0.5f * full, SampleZone(Zone(0.5f), P).Rs, full * 1e-6f);
        }

        [Test]
        public void GammaScaleZero_GivesZeroRs() =>
            Assert.AreEqual(0f, SampleZone(Zone(), P.WithGammaScale(0f)).Rs);

        [Test]
        public void GammaScale_IsLinear()
        {
            float baseline = SampleZone(Zone(), P).Rs;
            Assert.AreEqual(3f * baseline, SampleZone(Zone(), P.WithGammaScale(3f)).Rs, baseline * 1e-5f);
        }

        [Test]
        public void ZoneTypes_RatioOfGammas() =>
            Assert.AreEqual(0.325f / 0.144f,
                SampleZone(Zone(type: ZoneLightingType.AirfieldLike), P).Rs / SampleZone(Zone(), P).Rs, 1e-4f);

        [Test]
        public void Superposition_SumOfParts()
        {
            var first = City(Vector2.zero);
            var second = new CityData("m2", "Miasto 2", new Vector2(3f, -4f), 0.5f, 100000);
            var zone = Zone();
            var point = new Vector2(10f, 0f);
            var a = GlowModel.Evaluate(new[] { first }, NoZones, point, P);
            var b = GlowModel.Evaluate(new[] { second }, new[] { zone }, point, P);
            var combined = GlowModel.Evaluate(new[] { first, second }, new[] { zone }, point, P);
            Assert.AreEqual(a.Rm + b.Rm, combined.Rm, 1e-6f);
            Assert.AreEqual(a.Rs + b.Rs, combined.Rs, 1e-6f);
            Assert.AreEqual(a.R + b.R, combined.R, 1e-6f);
            Assert.AreEqual(combined.Rm + combined.Rs, combined.R);
            Assert.AreEqual(GlowModel.Magnitude(combined.R, P), combined.Mu, 1e-6f);
        }

        [Test]
        public void ShiftInvariance()
        {
            var offset = new Vector2(13f, -7f);
            var point = new Vector2(3f, -4f);
            var original = GlowModel.Evaluate(new[] { City(Vector2.zero) }, new[] { Zone() }, point, P);
            var shiftedZone = new IndustrialZoneData("s1", "Strefa", offset, 1f, 2f);
            var shifted = GlowModel.Evaluate(new[] { City(offset) }, new[] { shiftedZone }, point + offset, P);
            Assert.AreEqual(original.Rm, shifted.Rm, 1e-6f);
            Assert.AreEqual(original.Rs, shifted.Rs, 1e-6f);
            Assert.AreEqual(original.R, shifted.R, 1e-6f);
            Assert.AreEqual(original.Mu, shifted.Mu, 1e-6f);
        }

        [Test]
        public void Isotropy()
        {
            var cities = new[] { City(Vector2.zero) };
            var points = new[] { new Vector2(10f, 0f), new Vector2(0f, 10f), new Vector2(-10f, 0f), new Vector2(0f, -10f) };
            float expected = GlowModel.Evaluate(cities, NoZones, points[0], P).R;
            foreach (var point in points)
                Assert.AreEqual(expected, GlowModel.Evaluate(cities, NoZones, point, P).R, 1e-6f);
        }

        [Test]
        public void EmptyScenario_IsNaturalSky()
        {
            var scenario = ScriptableObject.CreateInstance<SimulationScenario>();
            try
            {
                var sample = GlowModel.Evaluate(scenario, Vector2.zero, P);
                var lists = GlowModel.Evaluate(NoCities, NoZones, Vector2.zero, P);
                Assert.AreEqual(0f, sample.Rm);
                Assert.AreEqual(0f, sample.Rs);
                Assert.AreEqual(0f, sample.R);
                Assert.AreEqual(22f, sample.Mu);
                Assert.AreEqual(0f, sample.ZoneSharePercent);
                Assert.IsFalse(float.IsNaN(sample.ZoneSharePercent));
                Assert.AreEqual(lists.R, sample.R);
                Assert.AreEqual(lists.Mu, sample.Mu);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(scenario);
            }
        }

        [Test]
        public void ZoneShare_IsPercentOfR()
        {
            var sample = GlowModel.Evaluate(new[] { City(Vector2.zero) }, new[] { Zone() }, Vector2.zero, P);
            Assert.AreEqual(100f * sample.Rs / sample.R, sample.ZoneSharePercent, 1e-6f);
        }

        [Test]
        public void NullInputs_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => GlowModel.Evaluate(null, NoZones, Vector2.zero, P));
            Assert.Throws<ArgumentNullException>(() => GlowModel.Evaluate(NoCities, null, Vector2.zero, P));
            Assert.Throws<ArgumentNullException>(() => GlowModel.Evaluate((SimulationScenario)null, Vector2.zero, P));
        }
    }
}
