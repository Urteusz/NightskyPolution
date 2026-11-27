using UnityEngine;

namespace NightSkySimulation.Model
{
    // Widmo lampy zmienia tylko barwę i rozkład łuny w widoku nieba. R na mapie jest fotopowe i od niego nie zależy.
    // Sód ma wartość 0, żeby strefy zapisane przed dodaniem pola zachowały dotychczasowe widmo.
    public enum LampSpectrum
    {
        [InspectorName("Sód wysokoprężny (CIE HP1)")]
        HighPressureSodium = 0,
        [InspectorName("LED ok. 4100 K (CIE LED-B3)")]
        Led4100K = 1
    }
}
