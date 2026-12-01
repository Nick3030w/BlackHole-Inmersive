using Capers.Simulation;
using NUnit.Framework;

namespace Capers.Tests
{
    public sealed class InfallTrajectoryTests
    {
        [Test]
        public void AnalyticTrajectoryRemainsFiniteAndCausalAcrossHorizon()
        {
            const double start = 8;
            double previous = start;
            for (int i = 0; i <= 1000; i++)
            {
                double t = i * InfallTrajectory.ProperDuration(start, InfallTrajectory.MinimumRadius) / 1000;
                double r = InfallTrajectory.Radius(start, t);
                Assert.That(r, Is.LessThanOrEqualTo(previous + 1e-12));
                Assert.That(double.IsNaN(r) || double.IsInfinity(r), Is.False);
                previous = r;
            }

            double crossing = InfallTrajectory.ProperDuration(start, 1);
            Assert.That(InfallTrajectory.Radius(start, crossing), Is.EqualTo(1).Within(1e-12));
            Assert.That(InfallTrajectory.OutgoingLightCoordinateSpeed(.9), Is.LessThan(0));
            Assert.That(InfallTrajectory.OutgoingLightCoordinateSpeed(1), Is.Zero);
            Assert.That(InfallTrajectory.RelativeRadialTide(.5), Is.EqualTo(8));
        }
    }
}
