using Capers.Interaction;
using Capers.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace Capers.Presentation
{
    public sealed class XrOpticalLab : MonoBehaviour
    {
        private static readonly string[] ProfileNames={"PCVR Performance","PCVR Balanced","PCVR Cinematic","Desktop Research"};
        private static readonly float[] OutputScale={.62f,.76f,.90f,1};
        private static readonly int[] Steps={320,440,560,740};
        private static readonly float[] RadialSteps={.119f,.096f,.074f,.052f};
        private static readonly float[] Stations={12,6,3,1.5f,1.01f,1,.99f,.8f,.5f,.28f};
        [SerializeField] private Camera eye;
        [SerializeField] private Material skyTemplate;
        [SerializeField] private TMP_Text telemetry;
        [SerializeField] private GameObject instruments;
        [SerializeField] private Transform trackingReference;
        private Material sky, previousSky;
        private OrbitalPlungeTrajectory trajectory;
        private Vector3 opticalPosition, beta;
        private float elapsed, nextText;
        private float savedScale;
        private double properTime;
        private int station,profile=1;
        private bool moving,orbital,crossed,hybrid=true,post=true,paused;
        private bool xr;
        public int StationIndex => station;
        public bool IsNativeXR => xr;
        public Camera HeadCamera => eye;
        public Material SkyMaterial => sky;

        private void Awake()
        {
            previousSky=RenderSettings.skybox;
            sky=new Material(skyTemplate);
            RenderSettings.skybox=sky;
            eye.clearFlags=CameraClearFlags.Skybox;
            eye.renderingPath=RenderingPath.Forward;
            savedScale=XRSettings.eyeTextureResolutionScale;
            xr=PcvrSession.DisplayRunning();
            if(xr)XRSettings.eyeTextureResolutionScale=OutputScale[profile];
#if UNITY_EDITOR
            else
            {
                foreach(var simulator in FindObjectsOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>(true))
                    simulator.gameObject.SetActive(true);
            }
#endif
            SetStation(0);
        }

        private void Update()
        {
            if(!xr)
            {
                var keys=Keyboard.current;
                if(keys!=null)
                {
                    if(keys.rightArrowKey.wasPressedThisFrame)NextStation();
                    if(keys.gKey.wasPressedThisFrame)BeginRadial();
                    if(keys.jKey.wasPressedThisFrame)BeginOrbital();
                    if(keys.kKey.wasPressedThisFrame)ToggleEngine();
                    if(keys.escapeKey.wasPressedThisFrame)Exit();
                }
            }
            if(!moving)return;
            if(paused)return;
            elapsed+=Time.unscaledDeltaTime;
            float progression=Mathf.Clamp01(elapsed/46);
            if(orbital)
            {
                properTime=trajectory.Duration*progression;
                var state=trajectory.At(properTime);
                opticalPosition=OrbitalLabPresenter.World(state.Position);
                beta=OrbitalLabPresenter.World(state.RainBeta);
            }
            else
            {
                properTime=InfallTrajectory.ProperDuration(12,.28)*progression;
                opticalPosition=new Vector3(0,.29f,-.956f).normalized*(float)InfallTrajectory.Radius(12,properTime);
                beta=Vector3.zero;
            }
            crossed|=opticalPosition.magnitude<=1;
            if(progression>=1)moving=false;
        }

        private void LateUpdate()
        {
            sky.SetVector("_CameraPosition",new Vector4(opticalPosition.x,opticalPosition.y,opticalPosition.z,0));
            sky.SetVector("_HeadAnchor",trackingReference.position);
            sky.SetFloat("_MetresToRs",(float)OpticalEye.SeparationInRs(1,4.3e6));
            sky.SetFloat("_ObserverOverride",1);
            sky.SetVector("_ObserverBeta",beta);
            sky.SetVector("_Disc",new Vector4(3,12.5f,8300,(float)properTime));
            sky.SetVector("_Solver",new Vector4(Steps[profile],RadialSteps[profile],profile==0?0:1,0));
            sky.SetVector("_Physics",new Vector4(1,1,1,1));
            sky.SetFloat("_Hybrid",hybrid?1:0);
            sky.SetFloat("_PointGain",hybrid?.58f:0);
            sky.SetFloat("_FilamentMix",hybrid?1:0);
            sky.SetFloat("_Exposure",1.07f);
            sky.SetFloat("_ToneMapping",post?1:0);
            sky.SetFloat("_SkyMip",profile==0?.9f:.55f);
            sky.SetFloat("_Footprint",2f/Mathf.Max(1,xr?XRSettings.eyeTextureHeight:eye.pixelHeight));
            if(Time.unscaledTime<nextText)return;
            nextText=Time.unscaledTime+.15f;
            telemetry.text=$"CAPERS  /  LABORATORIO PCVR\n{ProfileNames[profile]}  ·  {(hybrid?"Engine 2 híbrido":"V0.5 directo")}\n"+
                $"{(xr?$"OpenXR {XRSettings.eyeTextureWidth} × {XRSettings.eyeTextureHeight} por ojo":"Diagnóstico sin visor")}\n"+
                $"r/rS {opticalPosition.magnitude:F3}  ·  τ {properTime:F3} rS/c  ·  {(crossed?"Interior":"Exterior")}";
        }

        public void SetStation(int index)
        {
            if(crossed||moving)return;
            station=Mathf.Clamp(index,0,Stations.Length-1);
            opticalPosition=new Vector3(0,.29f,-.956f).normalized*Stations[station];
            beta=Vector3.zero;properTime=0;
            crossed=opticalPosition.magnitude<1;
        }

        public void NextStation() => SetStation((station+1)%Stations.Length);
        public void BeginRadial() => StartDescent(false);
        public void BeginOrbital() => StartDescent(true);
        public void ToggleEngine() => hybrid=!hybrid;
        public void ToggleTone() => post=!post;
        public void TogglePause() => paused=!paused;
        public void ToggleInstruments() => instruments.SetActive(!instruments.activeSelf);

        public void ChangeQuality()
        {
            profile=(profile+1)%ProfileNames.Length;
            if(xr)XRSettings.eyeTextureResolutionScale=OutputScale[profile];
        }

        private void StartDescent(bool useOrbital)
        {
            if(crossed||moving)return;
            if(useOrbital)trajectory=trajectory??new OrbitalPlungeTrajectory();
            orbital=useOrbital;moving=true;paused=false;elapsed=0;
        }

        public void ResetLab()
        {
            crossed=moving=paused=false;
            elapsed=0;SetStation(0);
        }

        public void Exit()
        {
            if(xr)XRSettings.eyeTextureResolutionScale=savedScale;
            PcvrSession.Shutdown();
            SceneManager.LoadScene("00_Bootstrap");
        }

        private void OnDestroy()
        {
            if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;
            if(xr&&XRSettings.enabled)XRSettings.eyeTextureResolutionScale=savedScale;
            if(sky!=null)Destroy(sky);
        }
    }
}
