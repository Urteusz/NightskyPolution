using System;
using NightSkySimulation.Model;
using NightSkySimulation.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace NightSkySimulation.Tests.EditMode
{
    public sealed class GlowModelParametersTests
    {
        [Test]
        public void Default_HasSourcedValues()
        {
            var p = GlowModelParameters.Default;
            Assert.AreEqual(2.5f, p.Alpha);
            Assert.AreEqual(4.85f, p.R0Km);
            Assert.AreEqual(15.54f, p.C);
            Assert.AreEqual(22f, p.Mu0);
            Assert.AreEqual(100000f, p.PRef);
            Assert.AreEqual(1f, p.ARefKm2);
            Assert.AreEqual(1f, p.GammaScale);
        }

        [Test]
        public void GammaFor_UsesTypeAndScale()
        {
            var original = GlowModelParameters.Default;
            var p = original.WithGammaScale(2f);
            Assert.AreEqual(0.288f, p.GammaFor(ZoneLightingType.IndustrialAverage), 1e-6f);
            Assert.AreEqual(0.650f, p.GammaFor(ZoneLightingType.AirfieldLike), 1e-6f);
            Assert.AreEqual(2f, p.GammaFor(ZoneLightingType.Conventional), 1e-6f);
            Assert.AreEqual(1f, original.GammaScale);
            Assert.AreEqual(original.Alpha, p.Alpha);
            Assert.AreEqual(original.R0Km, p.R0Km);
            Assert.AreEqual(original.C, p.C);
            Assert.AreEqual(original.Mu0, p.Mu0);
            Assert.AreEqual(original.PRef, p.PRef);
            Assert.AreEqual(original.ARefKm2, p.ARefKm2);
        }

        [Test]
        public void BaseGamma_UnknownType_Throws() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => GlowModelParameters.BaseGamma((ZoneLightingType)99));

        [Test]
        public void Constructors_SetFields()
        {
            var position = new Vector2(3f, -4f);
            var city = new CityData("m1", "Miasto", position, 0.5f, 77000);
            Assert.AreEqual("m1", city.Id);
            Assert.AreEqual("Miasto", city.DisplayName);
            Assert.AreEqual(position, city.PositionKm);
            Assert.AreEqual(0.5f, city.Emission);
            Assert.AreEqual(77000, city.Population);
            var zone = new IndustrialZoneData("s1", "Strefa", position, 0.5f, 2f);
            Assert.AreEqual("s1", zone.Id);
            Assert.AreEqual("Strefa", zone.DisplayName);
            Assert.AreEqual(position, zone.PositionKm);
            Assert.AreEqual(0.5f, zone.Emission);
            Assert.AreEqual(2f, zone.IlluminatedAreaKm2);
            Assert.AreEqual(ZoneLightingType.IndustrialAverage, zone.LightingType);
            Assert.AreEqual(ZoneLightingType.AirfieldLike,
                new IndustrialZoneData("s1", "Strefa", position, 1f, 2f, ZoneLightingType.AirfieldLike).LightingType);
            Assert.AreEqual(100000, new CityData().Population);
            Assert.AreEqual(1f, new IndustrialZoneData().IlluminatedAreaKm2);
            Assert.AreEqual(ZoneLightingType.IndustrialAverage, new IndustrialZoneData().LightingType);
        }
    }
}
