namespace NightSkySimulation.Simulation
{
    public readonly struct GlowSample
    {
        public readonly float Rm;
        public readonly float Rs;
        public readonly float R;
        public readonly float Mu;

        // Shared model contract: convert the zone fraction to percent; empty sky has no zone share.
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
