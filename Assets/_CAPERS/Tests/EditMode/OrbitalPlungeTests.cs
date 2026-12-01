using Capers.Simulation;
using NUnit.Framework;

namespace Capers.Tests
{
    public sealed class OrbitalPlungeTests
    {
        [Test]
        public void CapturedGeodesicAndTransportStayRegular()
        {
            var orbit=new OrbitalPlungeTrajectory();
            double previous=double.PositiveInfinity;
            bool crossed=false;
            foreach(var p in orbit.Samples)
            {
                Assert.That(p.Radius,Is.LessThan(previous));
                previous=p.Radius;
                Assert.That(p.Norm,Is.EqualTo(-1).Within(1e-9));
                Assert.That(p.MeasuredEnergy,Is.EqualTo(1).Within(1e-9));
                Assert.That(p.MeasuredMomentum,Is.EqualTo(OrbitalPlungeTrajectory.IllustrativeMomentum).Within(1e-9));
                Assert.That(p.AxisNorm,Is.EqualTo(1).Within(2e-6));
                Assert.That(p.AxisOrthogonality,Is.EqualTo(0).Within(2e-6));
                if(p.Radius<1)
                {
                    crossed=true;
                    Assert.That(InfallTrajectory.OutgoingLightCoordinateSpeed(p.Radius),Is.LessThan(0));
                }
            }
            Assert.That(crossed,Is.True);
            Assert.That(previous,Is.EqualTo(.28).Within(1e-10));
            Assert.That(orbit.At(orbit.Duration*.5).Tau,Is.EqualTo(orbit.Duration*.5));
            Assert.That(orbit.Samples[orbit.Samples.Count-1].Phi,Is.GreaterThan(6));
        }

        [Test]
        public void RejectsOrbitWithTurningPoint()
        {
            Assert.Throws<System.ArgumentException>(()=>new OrbitalPlungeTrajectory(1,2.2));
        }
    }
}
