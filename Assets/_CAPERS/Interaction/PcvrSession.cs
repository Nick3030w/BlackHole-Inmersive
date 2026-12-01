using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace Capers.Interaction
{
    public sealed class PcvrSession : MonoBehaviour
    {
        private const string Laboratory="05_XRRelativisticLab";
        [SerializeField] private bool allowAutomaticLaunch=true;
        public bool Busy { get; private set; }
        public string Status { get; private set; } = "";

        private void Start()
        {
            if(allowAutomaticLaunch && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-capers-pcvr")>=0)
                EnterPcvr();
        }

        public void EnterPcvr()
        {
            if(!Busy)StartCoroutine(Launch());
        }

        public void EnterDiagnostic()
        {
            if(!Busy)SceneManager.LoadScene(Laboratory);
        }

        private IEnumerator Launch()
        {
            Busy=true;
            Status="Buscando runtime OpenXR…";
            var manager=XRGeneralSettings.Instance?.Manager;
            if(manager==null)
            {
                Status="OpenXR no está configurado. El escritorio sigue disponible.";
                Busy=false;
                yield break;
            }
            if(manager.activeLoader==null)
            {
                var settings=OpenXRSettings.Instance;
                if(settings!=null)
                    settings.renderMode=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-capers-xr-multipass")>=0
                        ?OpenXRSettings.RenderMode.MultiPass:OpenXRSettings.RenderMode.SinglePassInstanced;
                yield return manager.InitializeLoader();
            }
            if(manager.activeLoader==null)
            {
                Status="OpenXR no pudo iniciar. Comprueba el runtime activo y conecta el visor.";
                Busy=false;
                yield break;
            }

            manager.StartSubsystems();
            float until=Time.realtimeSinceStartup+4;
            while(!DisplayRunning() && Time.realtimeSinceStartup<until)yield return null;
            if(!DisplayRunning())
            {
                Shutdown();
                Status="El runtime no presentó una pantalla XR. Puedes seguir en escritorio.";
                Busy=false;
                yield break;
            }

            yield return SceneManager.LoadSceneAsync(Laboratory);
        }

        public static bool DisplayRunning()
        {
            var displays=new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            foreach(var display in displays)if(display.running)return true;
            return false;
        }

        public static void Shutdown()
        {
            var manager=XRGeneralSettings.Instance?.Manager;
            if(manager?.activeLoader==null)return;
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }
    }
}
