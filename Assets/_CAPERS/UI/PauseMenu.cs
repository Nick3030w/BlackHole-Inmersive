using Capers.Core;
using Capers.Interaction;
using UnityEngine;

namespace Capers.UI
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private ExperienceDirector director;
        [SerializeField] private SpaceExplorerController explorer;
        [SerializeField] private ExpeditionAudio expeditionAudio;
        [SerializeField] private Capers.Presentation.RelativisticRenderer relativistic;
        [SerializeField] private PcvrSession pcvr;
        private float mouseSpeed = 0.14f;

        private void OnGUI()
        {
            bool home = director.Current.Index == 0;
            if ((!home && !director.Paused) || director.Busy) return;

            float height = explorer == null ? (pcvr==null?250:350) : (relativistic == null ? 480 : 590);
            Rect panel = new Rect(Screen.width / 2f - 190, (Screen.height - height) * .5f, 380, height);
            GUILayout.BeginArea(panel, GUI.skin.box);
            GUILayout.Space(12);
            GUILayout.Label(home ? "CAPERS  /  VIAJE MÁS ALLÁ DE LA LUZ" : "CAPERS  /  MISIÓN EN PAUSA");
            GUILayout.Space(14);
            if (home)
            {
                if (GUILayout.Button("Iniciar misión", GUILayout.Height(38))) director.NewSession();
                if (SessionProgress.Chapter > 0 && GUILayout.Button("Continuar misión", GUILayout.Height(38))) director.ContinueSession();
                if (director.HasLaboratory && GUILayout.Button("Laboratorio relativista", GUILayout.Height(38))) director.OpenLaboratory();
                if (pcvr!=null)
                {
                    GUI.enabled=!pcvr.Busy;
                    if(GUILayout.Button("Entrar en PCVR",GUILayout.Height(34)))pcvr.EnterPcvr();
                    if(GUILayout.Button("Laboratorio XR sin visor",GUILayout.Height(32)))pcvr.EnterDiagnostic();
                    GUI.enabled=true;
                    GUILayout.Label(pcvr.Status);
                }
            }
            else
            {
                if (GUILayout.Button("Reanudar", GUILayout.Height(34))) director.SetPause(false);
                if (director.Player != null && director.Player.Walking)
                {
                    GUILayout.Label("Sensibilidad del ratón");
                    mouseSpeed = GUILayout.HorizontalSlider(director.Player.Sensitivity, 0.04f, 0.35f);
                    director.Player.Sensitivity = mouseSpeed;
                }
                if (explorer != null)
                {
                    GUILayout.Label("WASD: navegar · Q/E: bajar/subir · F: frenar");
                    GUILayout.Label("Mayús: rápido · Ctrl: precisión · 1–3: vistas");
                    GUILayout.Label("G: inmersión · M: modo · L: escuchar la lente");
                    GUILayout.Label("Sensibilidad del ratón");
                    explorer.Sensitivity = GUILayout.HorizontalSlider(explorer.Sensitivity, .03f, .3f);
                    GUILayout.Label("Voz");
                    expeditionAudio.VoiceVolume = GUILayout.HorizontalSlider(expeditionAudio.VoiceVolume, 0, 1);
                    GUILayout.Label("Música de la simulación");
                    expeditionAudio.MusicVolume = GUILayout.HorizontalSlider(expeditionAudio.MusicVolume, 0, 1);
                    GUILayout.Label("Ambiente de la simulación");
                    expeditionAudio.AmbientVolume = GUILayout.HorizontalSlider(expeditionAudio.AmbientVolume, 0, 1);
                    bool english = GUILayout.Toggle(expeditionAudio.English, "Narración en inglés");
                    if (english != expeditionAudio.English) expeditionAudio.SetEnglish(english);
                    bool captions = GUILayout.Toggle(expeditionAudio.Captions, "Subtítulos");
                    if (captions != expeditionAudio.Captions) expeditionAudio.SetCaptions(captions);
                    if (relativistic != null)
                    {
                        string mode = relativistic.Mode == Capers.Presentation.RelativisticRenderer.View.Relativistic
                            ? "Geodésicas nulas" : "Campo visual V0.4";
                        if (GUILayout.Button("Render: " + mode, GUILayout.Height(27)))
                            relativistic.Select(relativistic.Mode == Capers.Presentation.RelativisticRenderer.View.Relativistic
                                ? Capers.Presentation.RelativisticRenderer.View.Legacy : Capers.Presentation.RelativisticRenderer.View.Relativistic);
                        if (GUILayout.Button("Perfil: " + relativistic.ProfileName, GUILayout.Height(27))) relativistic.ChangeProfile(1);
                        GUILayout.Label("Exposición de la presentación");
                        relativistic.Exposure = GUILayout.HorizontalSlider(relativistic.Exposure, .45f, 2.6f);
                    }
                    if (GUILayout.Button("Salir al inicio", GUILayout.Height(30))) director.ReturnToMenu();
                }
                if (GUILayout.Button("Repetir capítulo", GUILayout.Height(30))) director.Repeat();
                if (GUILayout.Button("Reiniciar misión", GUILayout.Height(30))) director.NewSession();
            }
            GUILayout.EndArea();
        }
    }
}
