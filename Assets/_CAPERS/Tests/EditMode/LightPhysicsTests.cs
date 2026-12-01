using Capers.Simulation;
using NUnit.Framework;

namespace Capers.Tests
{
    public sealed class LightPhysicsTests
    {
        [Test]
        public void VacuumSignalTravelsOneLightSecondInOneSecond()
        {
            Assert.That(LightPhysics.TravelSeconds(299792.458), Is.EqualTo(1d).Within(1e-8));
            Assert.That(LightPhysics.Frequency(500), Is.EqualTo(599584916000000d).Within(1d));
            Assert.That(LightPhysics.Energy(500), Is.EqualTo(2.47968397d).Within(1e-7));
        }

        [Test]
        public void DoublingImpactHalvesWeakDeflection()
        {
            Assert.That(LightPhysics.WeakDeflection(40), Is.EqualTo(LightPhysics.WeakDeflection(20) / 2));
        }

        [Test]
        public void AlignmentProducesUnitRadiusAndClocksRunSlowerInward()
        {
            Assert.That(LightPhysics.LensImage(0, true), Is.EqualTo(1d));
            Assert.That(LightPhysics.LensImage(0, false), Is.EqualTo(-1d));
            Assert.That(LightPhysics.StationaryClockRatio(2), Is.LessThan(LightPhysics.StationaryClockRatio(8)));
        }
    }
}
