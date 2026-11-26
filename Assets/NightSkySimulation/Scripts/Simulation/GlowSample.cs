namespace NightSkySimulation.Simulation
{
    // Wynik dla jednego punktu mapy.
    public readonly struct GlowSample
    {
        public readonly float Rm; // Wkład miast względem naturalnego tła.
        public readonly float Rs; // Wkład stref względem naturalnego tła.
        public readonly float R; // Rm + Rs.
        public readonly float Mu; // Całkowita jasność w mag/arcsec².
        // Udział stref w sztucznej poświacie, w %.
        public float ZoneSharePercent => R == 0f ? 0f : 100f * Rs / R;

        public GlowSample(float rm, float rs, float mu)
        {
            Rm = rm;
            Rs = rs;
            R = rm + rs;
            Mu = mu;
        }
    }
}
