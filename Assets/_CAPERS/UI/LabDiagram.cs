using Capers.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace Capers.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LabDiagram : Graphic
    {
        private static readonly float[] ClockRadii = { 1.2f, 1.5f, 2, 4, 8 };
        private int station, step;
        private float clocks;
        private static readonly Color Ink = new Color(.3f, .93f, 1f, 1);
        private static readonly Color Warm = new Color(1f, .65f, .34f, 1);
        private static readonly Color Dim = new Color(.3f, .58f, .72f, .28f);
        private static readonly Color[] Spectrum = { new Color(.55f,.4f,1), new Color(.15f,.75f,1),
            new Color(.3f,1,.35f), new Color(1,.65f,.22f), new Color(1,.22f,.17f) };
        public void Show(int experiment, int value, float seconds)
        {
            station = experiment;
            step = value;
            clocks = seconds;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            for (int i = 1; i < 8; i++) Segment(vertices, new Vector2(i / 8f, .07f), new Vector2(i / 8f, .93f), 1, Dim);
            for (int i = 1; i < 4; i++) Segment(vertices, new Vector2(.04f, i / 4f), new Vector2(.96f, i / 4f), 1, Dim);
            switch (station)
            {
                case 0:
                    Vector2 previous = new Vector2(.04f, .5f);
                    for (int i = 1; i <= 96; i++)
                    {
                        float t = i / 96f;
                        Vector2 p = new Vector2(.04f + .92f * t, .5f + Mathf.Sin(t * Mathf.PI * (11 - step)) * .29f);
                        Segment(vertices, previous, p, 3, Spectrum[step]);
                        previous = p;
                    }
                    break;
                case 1:
                    Segment(vertices, new Vector2(.09f,.5f), new Vector2(.91f,.5f), 3, Dim);
                    float end = .24f + step * .165f;
                    Segment(vertices, new Vector2(.09f,.5f), new Vector2(end,.5f), 5, Ink);
                    Ring(vertices,new Vector2(.09f,.5f), 9, Ink);
                    Ring(vertices,new Vector2(end,.5f), 9, Warm);
                    break;
                case 2:
                    Vector2 last = new Vector2(.05f,.67f);
                    float bend = (float)(LightPhysics.WeakDeflection(20 + step * 10) * 4.7);
                    Ring(vertices, new Vector2(.50f,.43f), 12, Warm);
                    for (int i = 1; i < 48; i++)
                    {
                        float x = i / 48f;
                        Vector2 p = new Vector2(.05f + x * .92f,.67f - Mathf.Pow(x, 2) * bend);
                        Segment(vertices,last,p,3,Ink);last=p;
                    }
                    break;
                case 3:
                    Vector2 centre = new Vector2(.55f,.5f);
                    Ring(vertices,centre,9,Dim);
                    float offset = (step - 2) * .45f;
                    Ring(vertices,new Vector2(.18f,.5f + offset * .25f),8,Warm);
                    if (step == 2) Ring(vertices,centre,32,Ink);
                    else
                    {
                        Ring(vertices,centre + Vector2.up * (float)LightPhysics.LensImage(offset,true) * .23f,8,Ink);
                        Ring(vertices,centre + Vector2.up * (float)LightPhysics.LensImage(offset,false) * .23f,6,Ink);
                    }
                    break;
                default:
                    Clock(vertices,new Vector2(.3f,.52f),clocks,Ink);
                    Clock(vertices,new Vector2(.7f,.52f),clocks * (float)LightPhysics.StationaryClockRatio(ClockRadii[step]),Warm);
                    break;
            }
        }

        private Vector2 Point(Vector2 p) => rectTransform.rect.min + Vector2.Scale(p,rectTransform.rect.size);
        private void Segment(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color) => Line(vh, Point(a), Point(b), width,color);

        private static void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color32 color)
        {
            Vector2 d=(b-a).normalized;
            Vector2 n=new Vector2(-d.y,d.x)*width*.5f;
            int i=vh.currentVertCount;
            vh.AddVert(a-n,color,Vector2.zero);vh.AddVert(a+n,color,Vector2.zero);
            vh.AddVert(b+n,color,Vector2.zero);vh.AddVert(b-n,color,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }

        private void Ring(VertexHelper vh, Vector2 centre, float r, Color color)
        {
            Vector2 c=Point(centre);
            Vector2 previous=c+Vector2.right*r;
            for(int i=1;i<=40;i++)
            {
                float a=i*Mathf.PI*2/40;Vector2 p=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                Line(vh,previous,p,2.5f,color);previous=p;
            }
        }

        private void Clock(VertexHelper vh, Vector2 centre, float seconds, Color color)
        {
            Ring(vh,centre,39,color);
            float angle=seconds*Mathf.PI*.5f;
            Vector2 start=Point(centre);Line(vh,start,start+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*31,3,color);
        }
    }
}
