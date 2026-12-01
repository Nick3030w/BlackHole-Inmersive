using System;

namespace Capers.Simulation
{
    public static class LightPhysics
    {
        public const double C = 299792458.0;
        private const double PlanckEvSeconds = 6.62607015e-34 / 1.602176634e-19;
        public static double Frequency(double nm) => C / (nm * 1e-9);
        public static double Energy(double nm) => PlanckEvSeconds * Frequency(nm);
        public static double TravelSeconds(double km) => km * 1000 / C;
        public static double WeakDeflection(double impactInRs) => 2 / impactInRs;
        public static double StationaryClockRatio(double radiusInRs) => Math.Sqrt(1 - 1 / radiusInRs);
        public static double LensImage(double offset, bool positive) => (offset + (positive ? 1 : -1) * Math.Sqrt(offset * offset + 4)) / 2;
    }
}
