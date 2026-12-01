using System;
using Capers.Simulation;
using NUnit.Framework;

namespace Capers.Tests
{
    public sealed class PainleveOpticsTests
    {
        [TestCase(.28)] [TestCase(.8)] [TestCase(.99)] [TestCase(1)] [TestCase(1.01)] [TestCase(12)]
        public void BackwardSkyRaysCanCrossTheHorizon(double radius)
        {
            var origin=new OpticalVector(0,0,radius);
            var sky=PainleveOptics.Trace(PainleveOptics.CameraRay(origin,new OpticalVector(0,0,1),false));
            Assert.That(sky.Boundary,Is.EqualTo(OpticalBoundary.sky));
            Assert.That(sky.EnergyError,Is.LessThan(2e-6));
        }

        [TestCase(.5)] [TestCase(1)] [TestCase(1.1)] [TestCase(12)]
        public void BackwardOutgoingCharacteristicApproachesPastHorizon(double radius)
        {
            var ray=PainleveOptics.CameraRay(new OpticalVector(0,0,radius),new OpticalVector(0,0,-1),false);
            Assert.That(PainleveOptics.Trace(ray).Boundary,Is.EqualTo(OpticalBoundary.PastHorizon));
        }

        [TestCase(2.57,false)] [TestCase(2.62,true)] [TestCase(20,true)]
        public void CriticalAndWeakFieldLimitsFollowImpactParameter(double impact,bool escapes)
        {
            const double radius=48;
            double angle=Math.Asin(impact*Math.Sqrt(1-1/radius)/radius);
            var initial=PainleveOptics.CameraRay(new OpticalVector(0,0,radius),
                new OpticalVector(Math.Sin(angle),0,-Math.Cos(angle)),true);
            var hit=PainleveOptics.Trace(initial);
            Assert.That(hit.Boundary==OpticalBoundary.sky,Is.EqualTo(escapes));
            Assert.That(PainleveOptics.AngularMomentum(initial).Norm/hit.Energy,Is.EqualTo(impact).Within(1e-9));
            Assert.That(hit.EnergyError,Is.LessThan(1e-5));
            Assert.That(hit.AngularError,Is.LessThan(1e-4));
            if(impact>10)
            {
                double bend=Math.Acos(OpticalVector.Dot(initial.Direction,hit.Final.Direction));
                Assert.That(bend,Is.InRange(.065,.18));
            }
        }

        [Test]
        public void SchwarzschildLandmarksAndHorizonProperTime()
        {
            Assert.That(PainleveOptics.CriticalImpact,Is.EqualTo(1.5*Math.Sqrt(3)).Within(1e-12));
            Assert.That(InfallTrajectory.PhotonSphere,Is.EqualTo(1.5));
            Assert.That(InfallTrajectory.MarginalStableOrbit,Is.EqualTo(3));
            Assert.That(InfallTrajectory.ProperDuration(1,0),Is.EqualTo(2d/3).Within(1e-12));
        }
    }
}
