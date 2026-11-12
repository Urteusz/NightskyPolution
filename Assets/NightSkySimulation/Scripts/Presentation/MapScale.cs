using System;
using System.Collections.Generic;

namespace NightSkySimulation.Presentation
{
    // Shared by the grid and rulers; ticks stay anchored to model coordinate zero.
    internal static class MapScale
    {
        public static double ChooseStep(double worldUnitsPerPixel, double uiScale)
        {
            double target = Math.Max(1e-6, worldUnitsPerPixel * 85d * uiScale);
            double magnitude = Math.Pow(10d, Math.Floor(Math.Log10(target)));
            double fraction = target / magnitude;
            double nice = fraction < 1.5d ? 1d : fraction < 3.5d ? 2d : fraction < 7.5d ? 5d : 10d;
            return nice * magnitude;
        }

        public static IEnumerable<double> Ticks(double min, double max, double step)
        {
            long first = (long)Math.Ceiling(min / step - 1e-8);
            long last = (long)Math.Floor(max / step + 1e-8);
            for (long index = first; index <= last; index++)
                yield return index * step;
        }
    }
}
