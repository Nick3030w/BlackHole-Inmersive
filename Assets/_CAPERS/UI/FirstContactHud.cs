using Capers.Core;
using Capers.Simulation;
using UnityEngine;

namespace Capers.UI
{
    public sealed class FirstContactHud : MonoBehaviour
    {
        [SerializeField] private FirstContactBench experience;
        private static readonly string[] StationNames = { "FRONTAL", "PLANO DEL DISCO", "VISTA ELEVADA" };
        private static readonly Color Cyan = new Color(0.42f, 0.93f, 0.97f);
        private static readonly Color Panel = new Color(0.026f, 0.06f, 0.085f, 0.91f);
        private GUIStyle header;
        private GUIStyle body;
        private GUIStyle accent;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            if (header == null)
            {
                header = new GUIStyle(GUI.skin.label) { fontSize = 27, fontStyle = FontStyle.Bold };
                body = new GUIStyle(GUI.skin.label) { fontSize = 14 };
                accent = new GUIStyle(body);
                header.normal.textColor = Color.white;
                body.normal.textColor = new Color(0.85f, 0.90f, 0.94f);
                accent.normal.textColor = Cyan;
            }

            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Clamp(Screen.height / 900f, 0.62f, 2.4f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            GUI.Label(new Rect(30, 27, 420, 25), "CAPERS  /  PRIMER CONTACTO", accent);
            GUI.Label(new Rect(30, 49, 650, 42), experience.InRoom ? "Estación de observación" : StationNames[experience.Station], header);

            if (experience.InRoom)
            {
                Block(new Rect(30, height - 87, 525, 55), Panel);
                GUI.Label(new Rect(44, height - 75, 490, 33), experience.CanInteract
                    ? "E   Activar la terminal más cercana"
                    : "WASD Moverse   /   Botón derecho Mirar   /   1–3 Vistas", body);
            }
            else
            {
                string controls = experience.Scientific
                    ? "1–3 Vistas   M Modo   V Visual   Espacio Emitir   R Reiniciar   Tab Volver"
                    : "1–3 Vistas   M Modo científico   V Visual   Tab Volver";
                Block(new Rect(30, height - 67, 600, 36), Panel);
                GUI.Label(new Rect(42, height - 62, 580, 28), controls, body);
                if (experience.Scientific)
                {
                    float left = width - 370;
                    Block(new Rect(left, 30, 340, 178), Panel);
                    Block(new Rect(left, 30, 3, 178), Cyan);
                    GUI.Label(new Rect(left + 15, 40, 315, 25), "SCHWARZSCHILD  /  MODO CIENTÍFICO", accent);
                    GUI.Label(new Rect(left + 15, 68, 315, 24), "Cian: horizonte 1 rS   /   Violeta: esfera 1,5 rS", body);
                    GUI.Label(new Rect(left + 15, 93, 315, 24), $"Parámetro de impacto crítico  {SchwarzschildRay.CriticalImpact:0.000} rS", body);
                    GUI.Label(new Rect(left + 15, 118, 315, 24), experience.ExperimentStatus, accent);
                    GUI.Label(new Rect(left + 15, 148, 315, 46), "Modelo idealizado sin rotación\nAproximación numérica • animación del pulso", body);
                }
            }

            if (experience.Fade > 0f)
                Block(new Rect(0, 0, width, height), new Color(0f, 0f, 0f, experience.Fade));

            GUI.matrix = previous;
        }

        private static void Block(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
