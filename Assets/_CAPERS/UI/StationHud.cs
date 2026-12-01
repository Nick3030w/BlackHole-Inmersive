using Capers.Core;
using Capers.Interaction;
using UnityEngine;

namespace Capers.UI
{
    public sealed class StationHud : MonoBehaviour
    {
        [SerializeField] private ExperienceDirector director;
        [SerializeField] private StationMission mission;
        [SerializeField] private InteractionSystem interaction;
        private GUIStyle label;
        private GUIStyle title;

        private void OnGUI()
        {
            if (director.Paused || Event.current.type != EventType.Repaint) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                title = new GUIStyle(label) { fontSize = 23, fontStyle = FontStyle.Bold };
                title.normal.textColor = new Color(.49f, .93f, 1);
            }

            float scale = Mathf.Clamp(Screen.height / 950f, 0.8f, 2.3f);
            Matrix4x4 saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            GUI.Label(new Rect(27, 25, 650, 36), "01  /  LA ESTACIÓN HORIZONTE", title);
            Vector3 offset = mission.Waypoint.position - director.Player.transform.position;
            float direction = Vector3.SignedAngle(director.Player.transform.forward, Vector3.ProjectOnPlane(offset, Vector3.up), Vector3.up);
            string cue = Mathf.Abs(direction) < 15f ? "DE FRENTE" : direction > 0f ? "DERECHA" : "IZQUIERDA";
            GUI.Label(new Rect(28, 64, 650, 30), $"Ve al puente de mando   /   {cue}   /   {offset.magnitude:0} m", label);
            GUI.Label(new Rect(width / 2f - 5, height / 2f - 10, 30, 30), "+", label);
            MissionTerminal terminal = interaction.Target();
            if (terminal != null) GUI.Label(new Rect(width / 2f - 88, height / 2f + 20, 350, 30), "E    " + terminal.Prompt, label);
            GUI.Label(new Rect(28, height - 48, 700, 32), "WASD Moverse   /   Ratón Mirar   /   E Interactuar   /   Esc Pausa", label);
            GUI.matrix = saved;
        }
    }
}
