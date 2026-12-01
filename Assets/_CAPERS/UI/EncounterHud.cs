using Capers.Core;
using Capers.Presentation;
using Capers.Simulation;
using UnityEngine;

namespace Capers.UI
{
    public sealed class EncounterHud : MonoBehaviour
    {
        [SerializeField] private EventHorizonEncounter encounter;
        private static readonly string[] Sites = { "FRONTAL", "PLANO DEL DISCO", "VISTA ELEVADA" };
        private static readonly string[] Lessons = {
            "Longitud de onda, frecuencia y energía del fotón", "Tiempo de viaje a la velocidad de la luz",
            "Desviación de la luz en un campo débil", "Imágenes múltiples y anillos de Einstein", "Ritmo de los relojes bajo la gravedad"
        };
        private GUIStyle headline, small, text;
        private static readonly Color Cyan = new Color(.4f, .9f, 1);
        private static readonly Color Dark = new Color(.021f, .045f, .066f, .94f);

        private void OnGUI()
        {
            if (encounter.Director.Paused || encounter.Director.Busy) return;
            if (encounter.Expedition != null && !encounter.Scientific && !encounter.Summary) return;
            if (headline == null)
            {
                headline = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
                small.normal.textColor = Cyan;
                text = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
                text.normal.textColor = new Color(.85f, .91f, .95f);
            }

            Matrix4x4 previous = GUI.matrix;
            float s = Mathf.Clamp(Screen.height / 900f, .72f, 2.4f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float w = Screen.width / s;
            float h = Screen.height / s;
            if (encounter.Summary)
            {
                DrawSummary(w, h);
            }
            else
            {
                GUI.Label(new Rect(30, 27, 680, 24), "03  /  EL PUNTO DE NO RETORNO", small);
                GUI.Label(new Rect(30, 49, 700, 42), encounter.Expedition == null
                    ? Sites[encounter.Station] : ExpeditionHud.Title(encounter.Expedition.Phase), headline);
                string visualDescription = encounter.Optics != null && encounter.Optics.PhysicalActive
                    ? "Geodésicas nulas   /   Disco y cielo idealizados"
                    : encounter.Expedition != null && encounter.Expedition.Radius < 12f
                        ? "Campo visual ilustrativo   /   Óptica aproximada"
                        : "Representación artística   /   El resplandor cálido marca el disco de acreción";
                GUI.Label(new Rect(30, 91, 720, 31), visualDescription, text);
                string controls = encounter.Scientific
                    ? "1–3 Vistas  /  M Modo  /  Flechas Ajustar  /  Espacio Pulso  /  R Reiniciar  /  Tab Registro"
                    : "1–3 Vistas   /   M Modo científico   /   Tab Registro   /   Esc Pausa";
                if (encounter.Expedition != null)
                    controls = encounter.Expedition.HasCrossed ? "Ratón: mirar · M: modo · Esc: pausa"
                        : encounter.Expedition.IsGuided ? "Ratón: mirar · G: cancelar inmersión · Esc: pausa"
                        : "WASD / Q/E: navegar · Flechas: ajustar b · Espacio: pulso · G: inmersión · Esc: pausa";
                Panel(new Rect(28, h - 58, 790, 37));
                GUI.Label(new Rect(39, h - 53, 723, 31), controls, text);
                if (encounter.Scientific && (encounter.Expedition == null || !encounter.Expedition.IsGuided))
                {
                    float left = w - 414;
                    Panel(new Rect(left, 31, 383, 306));
                    GUI.Label(new Rect(left + 15, 44, 353, 30), "EXPERIMENTO DE PULSOS  /  SCHWARZSCHILD", small);
                    GUI.Label(new Rect(left + 15, 77, 350, 70),
                        "Cian: horizonte a 1 rS\nVioleta: esfera de fotones a 1,5 rS\nLa sombra aparente es un fenómeno distinto.", text);
                    GUI.Label(new Rect(left + 15, 153, 350, 32),
                        $"Impact b = {encounter.Impact:0.000} rS   |   crítico {SchwarzschildRay.CriticalImpact:0.000} rS", small);
                    GUI.Label(new Rect(left + 15, 181, 350, 32), encounter.Track, small);
                    GUI.Label(new Rect(left + 15, 213, 350, 78),
                        encounter.Result.Length > 0 ? encounter.Result : "Objetivo: logra que el pulso pase cerca y escape. Ajusta b y emite un pulso.", text);
                    GUI.Label(new Rect(left + 15, 300, 355, 28), "Modelo idealizado sin rotación  /  aproximación numérica", small);
                }
            }
            GUI.matrix = previous;
        }

        private void DrawSummary(float w, float h)
        {
            bool completedDive = encounter.Expedition != null && encounter.Expedition.HasCrossed;
            if (completedDive) Panel(new Rect(0, 0, w, h));
            Rect panel = new Rect(w * .5f - 290, h * .5f - 266, 580, 532);
            Panel(panel);
            GUILayout.BeginArea(new Rect(panel.x + 24, panel.y + 21, panel.width - 48, panel.height - 42));
            GUILayout.Label("CAPERS  /  REGISTRO DE MISIÓN", small);
            GUILayout.Label(completedDive || encounter.Expedition == null ? "Viaje completado" : "Registro de expedición", headline);
            GUILayout.Label("Saliste de la Estación Horizonte, estudiaste la luz en el viaje y llegaste al agujero negro.", text);
            GUILayout.Space(8);
            int completed = SessionProgress.Completed;
            for (int i = 0; i < Lessons.Length; i++)
                GUILayout.Label(((completed & (1 << i)) != 0 ? "Registrado  /  " : "Pendiente  /  ") + Lessons[i], text);
            GUILayout.Space(7);
            string result = SessionProgress.FinalResult;
            GUILayout.Label(result.Length != 0 ? result : "Pulso final pendiente.", text);
            if (completedDive)
            {
                GUILayout.Label("Observaste la acreción, la esfera de fotones, el cruce causal y el aumento de las fuerzas de marea.", text);
                GUILayout.Label("La representación se detuvo a 0,28 rS. La apariencia de una singularidad queda fuera del modelo.", text);
            }
            GUILayout.FlexibleSpace();
            if (completedDive)
            {
                if (GUILayout.Button("Reiniciar simulación en exploración", GUILayout.Height(32)))
                    encounter.Expedition.RestartExploration();
            }
            else if (GUILayout.Button("Volver a la observación", GUILayout.Height(32))) encounter.Finish();
            if (GUILayout.Button("Repetir expedición", GUILayout.Height(32))) encounter.Director.Repeat();
            if (GUILayout.Button("Reiniciar misión", GUILayout.Height(32))) encounter.Director.NewSession();
            GUILayout.EndArea();
        }

        private static void Panel(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = Dark;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
