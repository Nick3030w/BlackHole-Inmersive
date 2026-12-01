using Capers.Core;
using Capers.Presentation;
using Capers.Simulation;
using TMPro;
using UnityEngine;

namespace Capers.UI
{
    public sealed class ExpeditionHud : MonoBehaviour
    {
        private static readonly string[] Titles = {
            "Llegada", "Exploración libre", "Disco de acreción", "Esfera de fotones", "Aproximación al horizonte",
            "Cruce del horizonte", "Descenso interior", "Fuerzas de marea", "Límite del modelo", "Registro final"
        };
        private static readonly string[] Notes = {
            "Observa el disco y la sombra en la representación artística.",
            "Navegación educativa en tres ejes. Radio exterior de observación limitado por el render.",
            "La emisión del gas caliente dibuja el disco. Su brillo y color son ilustrativos.",
            "Órbitas circulares de luz inestables a 1,5 rS. La órbita masiva marginal está a 3 rS.",
            "La sombra aparente es más amplia que el horizonte causal, situado a 1 rS.",
            "El horizonte es una frontera causal. La caída continúa sin una superficie sólida.",
            "Incluso el rayo radial dirigido hacia fuera disminuye su radio coordenado.",
            "El estiramiento radial y la compresión transversal aumentan al disminuir r.",
            "La simulación termina antes de r = 0. El interior mostrado es una interpretación.",
            "La expedición ha llegado al límite del modelo."
        };
        [SerializeField] private BlackHoleExpeditionDirector expedition;
        [SerializeField] private EventHorizonEncounter encounter;
        [SerializeField] private GameObject telemetryPanel;
        [SerializeField] private TMP_Text telemetry;
        private float nextUpdate;

        public static string Title(ExpeditionPhase phase) => Titles[(int)phase];

        private void Update()
        {
            bool visible = encounter.Scientific && !encounter.Summary && !encounter.Director.Paused;
            if (telemetryPanel.activeSelf != visible) telemetryPanel.SetActive(visible);
            if (!visible || Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + .12f;
            double r = expedition.Radius;
            string time = expedition.IsGuided ? $"{expedition.ProperTime:0.000} rS/c" : "sin caída guiada";
            string region = expedition.HasCrossed ? "interior · sin retorno causal" : "exterior";
            double tide = InfallTrajectory.RelativeRadialTide(r);
            int bars = Mathf.Clamp(Mathf.RoundToInt(Mathf.Log10((float)tide + 1) * 4), 0, 7);
            string radial = expedition.Phase == ExpeditionPhase.TidalForces
                ? $"[{new string('=', bars)}  •  {new string('=', bars)}]  radial\nCompresión transversal" : "";
            telemetry.text =
                $"<color=#74E4F5>{Titles[(int)expedition.Phase].ToUpperInvariant()}</color>\n" +
                $"Región: {region}\nr/rS  {r:0.000}     Δr/rS  {r - 1:+0.000;-0.000;0.000}\n" +
                $"Δr es radial coordenada.\nTiempo propio: {time}\nMarea radial / marea en rS: {tide:0.000}\n" +
                $"{Notes[(int)expedition.Phase]}\n<color=#E9A76A>{radial}</color>";
        }

        private void OnGUI()
        {
            float fade = expedition.EndFade;
            if (fade <= 0 || Event.current.type != EventType.Repaint) return;
            int depth = GUI.depth;
            Color color = GUI.color;
            GUI.depth = 200;
            GUI.color = new Color(0, 0, 0, fade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.depth = depth;
        }
    }
}
