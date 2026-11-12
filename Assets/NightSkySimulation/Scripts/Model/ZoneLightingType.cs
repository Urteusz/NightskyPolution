using UnityEngine;

namespace NightSkySimulation.Model
{
    public enum ZoneLightingType
    {
        // Stable serialized identifiers from the shared model contract.
        [InspectorName("Przemysł przeciętny (γ = 0,144)")]
        IndustrialAverage = 0,
        [InspectorName("Węzeł całonocny, jak lotnisko (γ = 0,325)")]
        AirfieldLike = 1,
        [InspectorName("Umowny, Sprawozdanie 2 (γ = 1)")]
        Conventional = 2
    }
}
