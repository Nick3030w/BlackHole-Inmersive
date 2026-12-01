using System.Collections.Generic;
using Capers.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Capers.Tests
{
    public sealed class SchwarzschildRayTests
    {
        [TestCase(3.5f, RayOutcome.Escaped, 8f)]
        [TestCase(2.603f, RayOutcome.Escaped, 8f)]
        [TestCase(2.3f, RayOutcome.Captured, 1f)]
        public void ClassifiesAtExpectedBoundary(float impact, RayOutcome expected, float radius)
        {
            var result = new List<Vector3>();
            Assert.That(SchwarzschildRay.Trace(impact, result), Is.EqualTo(expected));
            Assert.That(result.Count, Is.GreaterThan(2));
            Assert.That(result[result.Count - 1].magnitude, Is.EqualTo(radius).Within(0.0001f));
        }

        [Test]
        public void NearCriticalRaySpendsMoreSamplesNearThePhotonSphere()
        {
            var result = new List<Vector3>();
            SchwarzschildRay.Trace(3.5f, result);
            int ordinary = result.Count;
            SchwarzschildRay.Trace(2.603f, result);
            Assert.That(result.Count, Is.GreaterThan(ordinary));
            Assert.That(result.Exists(point => Mathf.Abs(point.magnitude - 1.5f) < 0.1f), Is.True);
        }
    }
}
