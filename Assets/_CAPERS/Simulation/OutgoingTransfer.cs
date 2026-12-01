using System;
using UnityEngine;

namespace Capers.Simulation
{
    public static class OutgoingTransfer
    {
        public const int Width=80, Height=72;
        public const float Minimum=.28f, Maximum=48f, MaxMu=-.25f;
        private static readonly float LogSpan=Mathf.Log(Maximum/Minimum);
        private static readonly float AngularSpan=Mathf.Acos(-MaxMu);

        // Axes are log(r/rS) and angle from the inward future direction in the rain frame.
        // Channels are outgoing future momentum (radial, tangential) and endpoint direction
        // angle (cos, sin) on the finite r=64 sphere. All entries are on one monotone sky branch.
        public static Texture2D Bake()
        {
            var tex=new Texture2D(Width,Height,TextureFormat.RGBAFloat,false,true)
                { name="Transferencia PG saliente", wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear };
            var data=new Color[Width*Height];
            for(int y=0;y<Height;y++)
            for(int x=0;x<Width;x++)
            {
                double radius=Minimum*Math.Exp(LogSpan*x/(Width-1));
                double mu=-Math.Cos(AngularSpan*y/(Height-1));
                var origin=new OpticalVector(radius,0,0);
                var momentum=new OpticalVector(mu,0,Math.Sqrt(Math.Max(0,1-mu*mu)));
                var ray=PainleveOptics.Trace(new PainleveOptics.State(origin,momentum,0));
                if(ray.Boundary!=OpticalBoundary.sky)throw new InvalidOperationException("La rama saliente no alcanzó el cielo.");
                OpticalVector endpoint=ray.Final.Position.Unit;
                data[x+y*Width]=new Color((float)ray.Final.Direction.X,(float)ray.Final.Direction.Z,
                    (float)endpoint.X,(float)endpoint.Z);
            }
            tex.SetPixels(data);tex.Apply(false,false);
            return tex;
        }

        public static bool TrySky(Texture2D table,Vector3 position,Vector3 momentum,float diskOuter,out Vector3 direction)
        {
            direction=default;
            float r=position.magnitude;
            if(r<Minimum||r>Maximum)return false;
            Vector3 n=position/r;
            float mu=Vector3.Dot(n,momentum);
            if(mu>MaxMu||mu<-.9998f)return false;
            Vector3 tangent=(momentum-n*mu).normalized;
            float u=(Width-1)*Mathf.Log(r/Minimum)/LogSpan;
            float v=(Height-1)*Mathf.Acos(-mu)/AngularSpan;
            int x=Mathf.Clamp(Mathf.FloorToInt(u),0,Width-2);
            int y=Mathf.Clamp(Mathf.FloorToInt(v),0,Height-2);
            Color value=Color.Lerp(Color.Lerp(table.GetPixel(x,y),table.GetPixel(x+1,y),u-x),
                Color.Lerp(table.GetPixel(x,y+1),table.GetPixel(x+1,y+1),u-x),v-y);
            float ey=n.y*value.b+tangent.y*value.a;
            // On this branch polar sweep is strictly less than π. For positions inside the
            // disk's outer radius, require an entire arc in a single open half-space.
            if(r<diskOuter && (Mathf.Abs(n.y)<.027f||Mathf.Abs(ey)<.027f||n.y*ey<=0))return false;
            direction=-(n*value.r+tangent*value.g).normalized;
            return true;
        }
    }
}
