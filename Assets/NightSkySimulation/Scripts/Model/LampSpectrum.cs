using UnityEngine;

namespace NightSkySimulation.Model
{
    // Keep sodium at zero for scenarios serialized before this field was added.
    public enum LampSpectrum
    {
        [InspectorName("Sód wysokoprężny (CIE HP1)")]
        HighPressureSodium = 0,
        [InspectorName("LED ok. 4100 K (CIE LED-B3)")]
        Led4100K = 1
    }
}
