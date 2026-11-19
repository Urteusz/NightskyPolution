using UnityEngine;

namespace NightSkySimulation.Model
{
    public enum ZoneLightingType
    {
        [InspectorName("Przemysł przeciętny (γ = 0,144)")]
        IndustrialAverage = 0,
        [InspectorName("Węzeł całonocny, jak lotnisko (γ = 0,325)")]
        AirfieldLike = 1,
        [InspectorName("Bardzo intensywne oświetlenie (γ = 1)")]
        Conventional = 2
    }
}
