using Capers.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Capers.Tests
{
    public sealed class OutgoingTransferTests
    {
        [Test]
        public void FilteredBranchStaysSkyAndAvoidsTheDisk()
        {
            var table=OutgoingTransfer.Bake();
            var rng=new System.Random(3403);
            try
            {
                int accepted=0,inside=0;
                for(int i=0;i<300;i++)
                {
                    float radius=.281f*Mathf.Exp((float)rng.NextDouble()*4.95f);
                    float mu=-.995f+(float)rng.NextDouble()*.744f;
                    Vector3 n=new Vector3(.52f,.77f,-.37f).normalized;
                    Vector3 tangent=Vector3.Cross(n,new Vector3((float)rng.NextDouble(),.17f,-.24f)).normalized;
                    Vector3 ray=n*mu+tangent*Mathf.Sqrt(1-mu*mu);
                    if(!OutgoingTransfer.TrySky(table,n*radius,ray,12.5f,out Vector3 fromTable))continue;
                    accepted++;
                    if(radius<1)inside++;
                    var traced=PainleveOptics.Trace(new PainleveOptics.State(new OpticalVector(n.x*radius,n.y*radius,n.z*radius),
                        new OpticalVector(ray.x,ray.y,ray.z),0),3,12.5);
                    Assert.That(traced.Boundary,Is.EqualTo(OpticalBoundary.sky));
                    Assert.That(traced.FirstDiskRadius,Is.Zero);
                    Vector3 expected=new Vector3(-(float)traced.Final.Direction.X,-(float)traced.Final.Direction.Y,-(float)traced.Final.Direction.Z);
                    Assert.That(Vector3.Angle(fromTable,expected),Is.LessThan(.4f));
                }
                Assert.That(accepted,Is.GreaterThan(120));
                Assert.That(inside,Is.GreaterThan(10));
            }
            finally { Object.DestroyImmediate(table); }
        }
    }
}
