using UnityEngine;

namespace NightSkySimulation.Simulation
{
    // Derived from CIE datasets licensed CC BY-SA 4.0: https://creativecommons.org/licenses/by-sa/4.0/
    // LED-B3: https://cie.co.at/datatable/relative-spectral-power-distributions-illuminants-representing-typical-led-lamps
    // HP1: https://doi.org/10.25039/CIE.DS.f6rvvnev
    // CIE 1931 2-degree observer: https://doi.org/10.25039/CIE.DS.xvudnb9b
    // Integrate SPD times the XYZ matching functions per band and normalize by total Y.
    internal static class LampSpectralBands
    {
        public static readonly (float WavelengthNm, Vector3 Xyz)[] LedB3 =
        {
            (433.51858f, new Vector3(0.0198093875f, 0.0009832900f, 0.0976276225f)),
            (451.79993f, new Vector3(0.0858707223f, 0.0119472021f, 0.4624350440f)),
            (488.70097f, new Vector3(0.0090277136f, 0.0510501088f, 0.0978677189f)),
            (532.96465f, new Vector3(0.0634154890f, 0.2796930510f, 0.0177428705f)),
            (570.72470f, new Vector3(0.3201377240f, 0.3941756440f, 0.0012820204f)),
            (613.53071f, new Vector3(0.5106466900f, 0.2621507040f, 0.0002220249f))
        };

        public static readonly (float WavelengthNm, Vector3 Xyz)[] HighPressureSodium =
        {
            (429.60266f, new Vector3(0.0051986249f, 0.0002294329f, 0.0254397110f)),
            (456.13715f, new Vector3(0.0120577361f, 0.0022789704f, 0.0675369775f)),
            (490.83431f, new Vector3(0.0022475443f, 0.0185711624f, 0.0291723422f)),
            (532.00655f, new Vector3(0.0041628553f, 0.0190322931f, 0.0015764249f)),
            (577.21461f, new Vector3(0.5144257880f, 0.5295349980f, 0.0011553607f)),
            (603.86064f, new Vector3(0.7451868180f, 0.4303531430f, 0.0004877397f))
        };
    }
}
