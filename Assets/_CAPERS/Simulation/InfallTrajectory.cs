using System;

namespace Capers.Simulation
{
    public static class InfallTrajectory
    {
        public const double Horizon = 1;
        public const double PhotonSphere = 1.5;
        public const double MarginalStableOrbit = 3;
        public const double MinimumRadius = .28;

        // E = 1 radial timelike geodesic. x = r/rS and T = c*tau/rS.
        public static double ProperDuration(double start, double end)
            => (2.0 / 3.0) * (Math.Pow(start, 1.5) - Math.Pow(end, 1.5));

        public static double Radius(double start, double properTime)
            => Math.Pow(Math.Max(Math.Pow(MinimumRadius, 1.5), Math.Pow(start, 1.5) - 1.5 * properTime), 2.0 / 3.0);

        // Stretching eigenvalue relative to its value at rS, for the same mass.
        public static double RelativeRadialTide(double x) => 1 / (x * x * x);

        // Radial outgoing light in ingoing PG coordinates, in units of c.
        public static double OutgoingLightCoordinateSpeed(double x) => 1 - 1 / Math.Sqrt(x);
    }
}
