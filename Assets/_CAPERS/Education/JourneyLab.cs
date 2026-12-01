using System;
using Capers.Core;
using Capers.Interaction;
using Capers.Simulation;
using Capers.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Capers.Education
{
    public sealed class JourneyLab : MonoBehaviour, IJourneyActions
    {
        [SerializeField] private ExperienceDirector director;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text brief;
        [SerializeField] private TMP_Text reading;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private TMP_Text progress;
        [SerializeField] private LabDiagram diagram;
        [SerializeField] private Button minus;
        [SerializeField] private Button plus;
        [SerializeField] private Button confirm;
        [SerializeField] private Button skip;
        [SerializeField] private Transform exterior;
        [SerializeField] private Transform destination;
        [SerializeField] private AudioSource briefingAudio;
        [SerializeField] private Transform narrationCue;

        private static readonly string[] Titles = {
            "Naturaleza de la luz", "Velocidad de la luz", "Curvatura del espacio-tiempo", "Lente gravitacional", "Dilatación gravitacional del tiempo"
        };
        private static readonly string[] Briefs = {
            "Cambia la longitud de onda y compara la frecuencia, la energía y el color visible aproximado.",
            "Cambia la distancia y compara los tiempos de viaje de la luz en el vacío.",
            "Ajusta el parámetro de impacto. La estimación supone un campo débil y el diagrama exagera la desviación.",
            "Mueve una fuente puntual respecto de la lente ideal y compara sus dos imágenes aparentes.",
            "Compara el ritmo de un reloj fijo a distintas distancias con el de un reloj lejano en el modelo de Schwarzschild."
        };
        private static readonly float[] RangeKm = { 1000, 12742, 384400, 1000000, 5000000 };
        private static readonly float[] Rs = { 1.2f, 1.5f, 2, 4, 8 };
        private int step = 2;
        private int station;
        private bool changed;
        private bool confirmed;
        private bool traveling;
        private float elapsed;
        private float clocks;
        private float nextRefresh;
        private Vector3 exteriorStart;
        private Vector3 destinationStartScale;

        public int Station => station;
        public bool Traveling => traveling;
        public bool Confirmed => confirmed;
        public bool ReadyToDepart => station == 4;

        private void Start()
        {
            exteriorStart = exterior.localPosition;
            destinationStartScale = destination.localScale;
            minus.onClick.AddListener(() => Adjust(-1));
            plus.onClick.AddListener(() => Adjust(1));
            confirm.onClick.AddListener(Primary);
            skip.onClick.AddListener(Finish);
            OpenStation();
            SetExterior(0);
        }

        private void Update()
        {
            if (director.Busy || director.Paused) return;
            if (!traveling)
            {
                if (station == 4)
                {
                    clocks += Time.unscaledDeltaTime;
                    if (clocks >= nextRefresh)
                    {
                        nextRefresh = clocks + .15f;
                        Refresh();
                    }
                }
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 3.6f);
            SetExterior(Mathf.Lerp(station, station + 1, Mathf.SmoothStep(0, 1, t)));
            if (t >= 1f)
            {
                station++;
                OpenStation();
            }
        }

        public void Adjust(int delta)
        {
            if (traveling || director.Paused || director.Busy) return;
            int value = Mathf.Clamp(step + delta, 0, 4);
            changed |= value != step;
            step = value;
            confirmed = false;
            clocks = nextRefresh = 0;
            Refresh();
        }

        public void Primary()
        {
            if (traveling || director.Paused || director.Busy) return;
            if (confirmed)
            {
                if (station == 4) director.Advance();
                else
                {
                    traveling = true;
                    elapsed = 0;
                    progress.text = "EN TRÁNSITO  /  Distancia y tiempo comprimidos";
                    feedback.text = "En camino hacia: " + Titles[station + 1];
                    SetButtons();
                }
                return;
            }
            if (!changed)
            {
                feedback.text = "Cambia un parámetro antes de confirmar.";
                return;
            }
            confirmed = true;
            SessionProgress.RecordExperiment(station);
            Refresh();
        }

        public void Finish()
        {
            if (ReadyToDepart && !traveling && !director.Paused) director.Advance();
        }

        public void Select(int index) { }
        public void Secondary() { }
        public void ResetAction()
        {
            if (traveling || director.Paused) return;
            step = 2;
            changed = confirmed = false;
            clocks = 0;
            Refresh();
        }

        private void OpenStation()
        {
            traveling = changed = confirmed = false;
            clocks = nextRefresh = 0;
            step = 2;
            title.text = Titles[station];
            brief.text = Briefs[station];
            progress.text = $"02  /  A TRAVÉS DEL UNIVERSO   •   {station + 1}/5\nViaje en pausa   |   Distancia y tiempo comprimidos";
            if (narrationCue != null)
            {
                briefingAudio.Stop();
                narrationCue.localPosition = new Vector3(0, -100, station * 3);
            }
            Refresh();
        }

        private void Refresh()
        {
            switch (station)
            {
                case 0:
                    double nm = 420 + 60 * step;
                    reading.text = $"{nm:0} nm   |   {LightPhysics.Frequency(nm) / 1e12:0} THz   |   {LightPhysics.Energy(nm):0.00} eV";
                    break;
                case 1:
                    reading.text = $"{RangeKm[step]:N0} km   |   {LightPhysics.TravelSeconds(RangeKm[step]):0.000000} s";
                    break;
                case 2:
                    double impact = 20 + step * 10;
                    reading.text = $"b = {impact:0} rS   |   desviación ≈ {LightPhysics.WeakDeflection(impact) * 180 / Math.PI:0.00}°";
                    break;
                case 3:
                    double offset = (step - 2) * .45;
                    reading.text = Math.Abs(offset) < .001 ? "Fuente alineada   |   Anillo de Einstein"
                        : $"Fuente y = {offset:0.00}   |   Imágenes {LightPhysics.LensImage(offset, false):0.00}, {LightPhysics.LensImage(offset, true):0.00} θE";
                    break;
                default:
                    double ratio = LightPhysics.StationaryClockRatio(Rs[step]);
                    reading.text = $"r = {Rs[step]:0.0} rS   |   Lejano {clocks:0.0} s   |   Cercano {clocks * ratio:0.0} s";
                    break;
            }
            diagram.Show(station, step, clocks);
            feedback.text = confirmed ? (station == 4 ? "Registrado. Confirma para acercarte al horizonte." : "Registrado. Confirma para reanudar el viaje.")
                : "Flechas: ajustar   E: confirmar   R: reiniciar";
            SetButtons();
        }

        private void SetButtons()
        {
            minus.interactable = plus.interactable = confirm.interactable = !traveling;
            skip.gameObject.SetActive(ReadyToDepart);
        }

        private void SetExterior(float route)
        {
            exterior.localPosition = exteriorStart - Vector3.forward * (route * 32f);
            destination.localScale = destinationStartScale * Mathf.Lerp(.07f, 1f, Mathf.InverseLerp(1, 4, route));
        }
    }
}
