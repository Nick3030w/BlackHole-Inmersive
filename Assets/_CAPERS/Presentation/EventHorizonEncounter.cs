using Capers.Core;
using Capers.Interaction;
using Capers.Simulation;
using UnityEngine;

namespace Capers.Presentation
{
    public sealed class EventHorizonEncounter : MonoBehaviour, IJourneyActions
    {
        [SerializeField] private ExperienceDirector director;
        [SerializeField] private ObservationStations stations;
        [SerializeField] private ScientificExperiment experiment;
        [SerializeField] private BlackHoleVisual visual;
        [SerializeField] private Camera observer;
        [SerializeField] private Transform center;
        [SerializeField] private BlackHoleExpeditionDirector expedition;
        [SerializeField] private RelativisticRenderer optics;
        private Vector3 arrivalTarget;
        private float arrivalTime;
        private bool arriving;
        public bool Scientific { get; private set; }
        public bool Summary { get; private set; }
        public float Impact { get; private set; } = 2.603f;
        public string Result { get; private set; } = "";
        public string Track => experiment.Status;
        public int Station => stations.Selected;
        public ExperienceDirector Director => director;
        public BlackHoleExpeditionDirector Expedition => expedition;
        public RelativisticRenderer Optics => optics;

        public void ToggleRender()
        {
            if (optics == null) return;
            optics.Select(optics.Mode == RelativisticRenderer.View.Relativistic
                ? RelativisticRenderer.View.Legacy : RelativisticRenderer.View.Relativistic);
        }

        private void Start()
        {
            if (expedition != null) return;
            stations.Select(0);
            arrivalTarget = observer.transform.position;
            observer.transform.position = Vector3.Lerp(center.position, arrivalTarget, 2.5f);
            arriving = true;
        }

        private void Update()
        {
            if (!arriving || director.Paused || director.Busy) return;
            arrivalTime += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(arrivalTime / 5.4f);
            observer.transform.position = Vector3.Lerp(center.position, arrivalTarget, Mathf.Lerp(2.5f, 1, Mathf.SmoothStep(0, 1, t)));
            arriving = t < 1;
        }

        public void Primary()
        {
            if (!Scientific || Summary || director.Paused || director.Busy ||
                (expedition != null && (expedition.IsGuided || expedition.HasCrossed))) return;
            float critical = SchwarzschildRay.CriticalImpact;
            int slot = Impact < critical ? 2 : Impact <= 2.75f ? 1 : 0;
            string label = slot == 2 ? "SUBCRÍTICO" : slot == 1 ? "CERCA DEL LÍMITE" : "PASO LEJANO";
            switch (experiment.EmitImpact(Impact, slot, label))
            {
                case RayOutcome.Captured:
                    Result = "Captura. El parámetro de impacto era inferior al valor crítico. Una vez cruzado el horizonte, el rayo no puede regresar.";
                    break;
                case RayOutcome.Escaped:
                    Result = slot == 1 ? "Paso cercano logrado. El rayo cambió de dirección fuera de la esfera de fotones y escapó."
                        : "Escape. El parámetro de impacto era grande y el rayo se desvió más lejos.";
                    break;
                default:
                    Result = "Sin resolver dentro del límite numérico. Ajusta el parámetro de impacto y repite.";
                    break;
            }
            SessionProgress.RecordFinal(Result);
        }

        public void Adjust(int step)
        {
            if (!Scientific || Summary) return;
            Impact = Mathf.Clamp(Impact + step * 0.025f, 2.25f, 3.65f);
        }

        public void Select(int index)
        {
            if (Summary) return;
            if (expedition != null)
            {
                expedition.Select(index);
                return;
            }
            arriving = false;
            stations.Select(index);
        }

        public void Secondary()
        {
            if (Summary) return;
            Scientific = !Scientific;
            experiment.gameObject.SetActive(Scientific);
        }

        public void ResetAction()
        {
            experiment.ResetExperiment();
            Impact = 2.603f;
            Result = "";
        }

        public void Finish()
        {
            if (expedition != null && expedition.Phase == ExpeditionPhase.MissionDebrief) return;
            Summary = !Summary;
        }

        public void OpenDebrief() => Summary = true;
        public void CloseDebrief() => Summary = false;

        public void ToggleVisual() => visual.UsePrototype(!visual.UsesPrototype);
    }
}
