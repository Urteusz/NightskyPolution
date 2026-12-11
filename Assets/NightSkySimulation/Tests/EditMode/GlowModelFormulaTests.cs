using NightSkySimulation.Model;
using NightSkySimulation.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace NightSkySimulation.Tests.EditMode
{
    public sealed class GlowModelFormulaTests
    {
        private static readonly GlowModelParameters P = GlowModelParameters.Default;

        private static IndustrialZoneData Zone(ZoneLightingType type) =>
            new IndustrialZoneData("s1", "Strefa", Vector2.zero, 0.5f, 2f, type);

        [Test]
        public void CityEmission_ReferenceCity_IsOne() =>
            Assert.AreEqual(1f, GlowModel.CityEmission(new CityData("m1", "Miasto", Vector2.zero, 1f, 100000), P), 1e-6f);

        [Test]
        public void ZoneEmission_IndustrialAverage() =>
            Assert.AreEqual(0.144f, GlowModel.ZoneEmission(Zone(ZoneLightingType.IndustrialAverage), P), 1e-6f);

        [Test]
        public void ZoneEmission_AirfieldLike() =>
            Assert.AreEqual(0.325f, GlowModel.ZoneEmission(Zone(ZoneLightingType.AirfieldLike), P), 1e-6f);

        [Test]
        public void ZoneEmission_Conventional() =>
            Assert.AreEqual(1f, GlowModel.ZoneEmission(Zone(ZoneLightingType.Conventional), P), 1e-6f);

        [Test]
        public void ZoneEmission_GammaScaleDoubles()
        {
            var zone = Zone(ZoneLightingType.IndustrialAverage);
            Assert.AreEqual(2f * GlowModel.ZoneEmission(zone, P),
                GlowModel.ZoneEmission(zone, P.WithGammaScale(2f)), 1e-6f);
        }

        [Test]
        public void Kernel_AtSource_IsOne() => Assert.AreEqual(1f, GlowModel.Kernel(0f, P), 1e-6f);

        [Test]
        public void Kernel_DecreasesWithDistance()
        {
            Assert.Less(GlowModel.Kernel(1600f, P), GlowModel.Kernel(25f, P));
            Assert.Less(GlowModel.Kernel(25f, P), GlowModel.Kernel(1f, P));
        }

        [Test]
        public void Kernel_At40km_MatchesCalibration() =>
            Assert.AreEqual(0.00503f, GlowModel.Kernel(1600f, P), 0.00005f);

        [Test]
        public void Magnitude_NoArtificialLight_IsMu0() => Assert.AreEqual(22f, GlowModel.Magnitude(0f, P), 1e-6f);

        [Test]
        public void Magnitude_GarstangTableIII() =>
            // Garstang (1986), Table III: total brightness 836, natural background 56.
            Assert.AreEqual(19.07f, GlowModel.Magnitude(836f / 56f - 1f, P), 0.01f);

        [Test]
        public void Magnitude_DecreasesWhenRGrows() =>
            Assert.Less(GlowModel.Magnitude(10f, P), GlowModel.Magnitude(1f, P));
    }
}
