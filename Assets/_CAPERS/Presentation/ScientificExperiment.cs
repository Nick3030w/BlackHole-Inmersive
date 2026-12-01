using System.Collections.Generic;
using Capers.Education;
using Capers.Simulation;
using UnityEngine;

namespace Capers.Presentation
{
    public sealed class ScientificExperiment : MonoBehaviour
    {
        [SerializeField] private ExperimentDefinition definition;
        [SerializeField] private LineRenderer horizon;
        [SerializeField] private LineRenderer photonSphere;
        [SerializeField] private LineRenderer[] rays;

        private readonly List<Vector3> samples = new List<Vector3>(1201);
        private Vector3[] pulse = System.Array.Empty<Vector3>();
        private LineRenderer activeRay;
        private float elapsed;

        public int NextRay { get; private set; }
        public int VisibleSamples => activeRay == null ? 0 : activeRay.positionCount;
        public string Status { get; private set; } = "LISTO";

        private void Awake()
        {
            Circle(horizon, 1f);
            Circle(photonSphere, SchwarzschildRay.PhotonSphere);
        }

        public void Emit()
        {
            int index = NextRay;
            NextRay = (NextRay + 1) % definition.Count;
            string label = index == 1 ? "CERCA DEL LÍMITE" : index == 0 ? "ESCAPE" : "CAPTURA";
            EmitImpact(definition.Impact(index), index, label);
        }

        public RayOutcome EmitImpact(float impact, int traceSlot, string label)
        {
            if (activeRay != null)
                Draw(activeRay, pulse.Length);

            RayOutcome outcome = SchwarzschildRay.Trace(impact, samples);
            activeRay = rays[Mathf.Clamp(traceSlot, 0, rays.Length - 1)];
            activeRay.positionCount = 0;
            pulse = samples.ToArray();
            elapsed = 0f;
            Draw(activeRay, Mathf.Min(1, pulse.Length));
            string result = outcome == RayOutcome.Captured ? "CAPTURADO"
                : outcome == RayOutcome.Escaped ? "ESCAPÓ" : "SIN RESOLVER";
            Status = $"{label} / {result}  |  b = {impact:0.000} rS";
            return outcome;
        }

        public void ResetExperiment()
        {
            foreach (LineRenderer ray in rays)
                ray.positionCount = 0;

            activeRay = null;
            NextRay = 0;
            Status = "LISTO";
        }

        private void Update()
        {
            if (activeRay == null || activeRay.positionCount >= pulse.Length)
                return;

            elapsed += Time.unscaledDeltaTime;
            int count = Mathf.Min(pulse.Length, 1 + Mathf.FloorToInt(elapsed * pulse.Length / 1.8f));
            Draw(activeRay, count);
        }

        private void Draw(LineRenderer ray, int count)
        {
            int previous = ray.positionCount;
            ray.positionCount = count;
            for (int i = previous; i < count; i++)
                ray.SetPosition(i, pulse[i]);
        }

        private static void Circle(LineRenderer line, float radius)
        {
            const int segments = 96;
            line.positionCount = segments;
            line.loop = true;
            for (int i = 0; i < segments; i++)
            {
                float angle = 2f * Mathf.PI * i / segments;
                line.SetPosition(i, radius * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
            }
        }
    }
}
