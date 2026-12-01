using System.Collections.Generic;
using UnityEngine;

namespace Capers.Simulation
{
    public enum RayOutcome { Escaped, Captured, Unresolved }

    public static class SchwarzschildRay
    {
        public static readonly float CriticalImpact = 1.5f * Mathf.Sqrt(3f);
        public const float PhotonSphere = 1.5f;
        public const float StartRadius = 8f;

        // u = r_s/r, with azimuth as the integration variable.
        // The orbit equation for an equatorial null geodesic is u'' = 3u²/2 - u.
        public static RayOutcome Trace(float impact, List<Vector3> points)
        {
            points.Clear();
            if (impact <= 0f || float.IsNaN(impact) || impact >= 8f)
                return RayOutcome.Unresolved;

            const float step = 0.018f;
            const float start = 1f / StartRadius;
            var state = new Vector2(start, Mathf.Sqrt(1f / (impact * impact) - start * start + start * start * start));
            AddPoint(points, 0f, StartRadius);
            for (int i = 1; i <= 1200; i++)
            {
                Vector2 a = Derivative(state);
                Vector2 b = Derivative(state + a * (step * 0.5f));
                Vector2 c = Derivative(state + b * (step * 0.5f));
                Vector2 d = Derivative(state + c * step);
                Vector2 next = state + (a + 2f * (b + c) + d) * (step / 6f);
                float boundary = next.x >= 1f ? 1f : start;
                if (next.x >= 1f || next.x <= start)
                {
                    float fraction = (boundary - state.x) / (next.x - state.x);
                    AddPoint(points, (i - 1 + fraction) * step, 1f / boundary);
                    return boundary == 1f ? RayOutcome.Captured : RayOutcome.Escaped;
                }

                AddPoint(points, i * step, 1f / next.x);
                state = next;
            }

            return RayOutcome.Unresolved;
        }

        private static Vector2 Derivative(Vector2 state)
        {
            return new Vector2(state.y, 1.5f * state.x * state.x - state.x);
        }

        private static void AddPoint(List<Vector3> points, float angle, float radius)
        {
            points.Add(new Vector3(-Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
    }
}
