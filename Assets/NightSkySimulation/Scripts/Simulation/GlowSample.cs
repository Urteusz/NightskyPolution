namespace NightSkySimulation.Simulation
{
    public readonly struct GlowSample
    {
        public readonly float Rm; // City contribution relative to the natural background.
        public readonly float Rs; // Zone contribution relative to the natural background.
        public readonly float R;
        public readonly float Mu; // Total sky brightness in mag/arcsec^2.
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
