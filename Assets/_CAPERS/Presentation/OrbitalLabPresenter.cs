using Capers.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Capers.Presentation
{
    [RequireComponent(typeof(RelativisticLab))]
    public sealed class OrbitalLabPresenter : MonoBehaviour
    {
        private static readonly Quaternion Inclination=Quaternion.Euler(21,0,0);
        private RelativisticLab lab;
        private OrbitalPlungeTrajectory orbit;
        private float elapsed;
        private bool running,orbital,follow=true;
        private string status="";
        private bool showInfo=true;
        public bool HasCrossed { get; private set; }

        private void Awake()=>lab=GetComponent<RelativisticLab>();

        public static Vector3 World(OpticalVector v)=>Inclination*new Vector3((float)v.X,(float)v.Y,(float)v.Z);

        public void PreviewOrbital(float progress)
        {
            orbit=orbit??new OrbitalPlungeTrajectory();
            lab.Observer.UseEngineTwo(true);
            lab.Observer.NasaBenchmark=true;
            orbital=true;
            orbitalSample(Mathf.Clamp01(progress)*orbit.Duration);
        }

        private void Update()
        {
            var keys=Keyboard.current;
            if(keys==null)return;
            if(keys.kKey.wasPressedThisFrame)
            {
                bool next=!lab.Observer.EngineTwo;
                if(!next)Stop();
                lab.Observer.UseEngineTwo(next);
            }
            if(keys.uKey.wasPressedThisFrame)lab.Observer.Hybrid=!lab.Observer.Hybrid;
            if(keys.hKey.wasPressedThisFrame)lab.Observer.PostProcessing=!lab.Observer.PostProcessing;
            if(keys.jKey.wasPressedThisFrame)
            {
                Stop();orbit=orbit??new OrbitalPlungeTrajectory();
                lab.Observer.UseEngineTwo(true);lab.Observer.NasaBenchmark=true;
                running=true;orbital=true;
            }
            if(keys.gKey.wasPressedThisFrame){Stop();running=true;orbital=false;}
            if(keys.pageUpKey.wasPressedThisFrame||keys.pageDownKey.wasPressedThisFrame)Stop();
            if(keys.yKey.wasPressedThisFrame)follow=!follow;
            if(keys.tabKey.wasPressedThisFrame)showInfo=!showInfo;
            if(!running)return;
            elapsed+=Time.unscaledDeltaTime;
            float progress=Mathf.Clamp01(elapsed/43);
            if(orbital)orbitalSample(orbit.Duration*progress);
            else
            {
                double tau=InfallTrajectory.ProperDuration(12,InfallTrajectory.MinimumRadius)*progress;
                lab.Observer.LabStationary=false;
                lab.SetPose((float)InfallTrajectory.Radius(12,tau),2);
                status=$"Caída radial · τ {tau:F3} rS/c";
            }
            if(progress>=1)running=false;
        }

        private void Stop()
        {
            lab.Observer.OrbitalBeta=null;
            running=false;elapsed=0;HasCrossed=false;status="";
        }

        private void orbitalSample(double tau)
        {
            var state=orbit.At(tau);
            var eye=lab.Observer;
            eye.OrbitalBeta=World(state.RainBeta);
            eye.transform.position=World(state.Position);
            if(follow)
            {
                // Desktop presentation may follow the transported reference. XR uses only
                // the frame for diagnostics and leaves the tracked camera rotation untouched.
                Vector3 axis=World(state.RestAxis);
                Vector3 normal=Inclination*Vector3.up;
                eye.transform.rotation=Quaternion.LookRotation(-axis,normal);
            }
            HasCrossed|=state.Radius<=1;
            status=$"Captura orbital ilustrativa · E=1 · L=1,965 rS c · τ {tau:F3} rS/c · Δφ {state.Phi:F2} rad";
        }

        private void OnGUI()
        {
            if(!showInfo||!lab.InterfaceVisible)return;
            GUI.Box(new Rect(15,290,610,64),"");
            GUI.Label(new Rect(27,299,590,24),"K V0.5/V0.6 · U híbrido · J órbita · G radial · Y encuadre · H posprocesado");
            string mode=lab.Observer.EngineTwo?(lab.Observer.Hybrid?"V0.6 híbrido":"V0.6 directo"):"V0.5 directo";
            GUI.Label(new Rect(27,323,590,24),mode+"  "+status);
        }
    }
}
