using Capers.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Capers.Tests
{
    public sealed class OpticalEyeTests
    {
        [Test]
        public void AsymmetricMatricesReconstructDifferentEyeRays()
        {
            var l=Matrix4x4.Frustum(-.15f,.10f,-.10f,.11f,.1f,50);
            var r=Matrix4x4.Frustum(-.10f,.15f,-.10f,.11f,.1f,50);
            Vector3 left=OpticalEye.Direction(l,Matrix4x4.identity,Vector2.zero);
            Vector3 right=OpticalEye.Direction(r,Matrix4x4.identity,Vector2.zero);
            Assert.That(left.x,Is.LessThan(0));
            Assert.That(right.x,Is.GreaterThan(0));
            Assert.That(left.y,Is.EqualTo(right.y).Within(1e-6));
            Assert.That(left.z,Is.LessThan(0));
            foreach(var p in new[]{l,r})
            {
                Vector3 d=OpticalEye.Direction(p,Matrix4x4.identity,new Vector2(.3f,-.44f));
                Vector4 projected=p*new Vector4(d.x,d.y,d.z,1);
                Assert.That(projected.x/projected.w,Is.EqualTo(.3f).Within(1e-5));
                Assert.That(projected.y/projected.w,Is.EqualTo(-.44f).Within(1e-5));
            }
        }

        [Test]
        public void IpdRemainsMetresRatherThanSchwarzschildRadii()
        {
            Assert.That(OpticalEye.SeparationInRs(.064,4.3e6),Is.InRange(4e-12,6e-12));
        }
    }
}
