using Capers.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Capers.Presentation
{
    public sealed class RelativisticLab : MonoBehaviour
    {
        public static readonly float[] ObservationRadii={12,6,3,1.5f,1.1f,1.01f,1,.99f,.8f,.5f,.28f};
        [SerializeField] private RelativisticRenderer observer;
        [SerializeField] private LineRenderer path;
        private int index, direction, mass=2;
        private bool visible=true;
        private bool pathVisible;
        private string raySummary="";
        private static readonly double[] Masses={10,1000,1e6,1e8};

        public RelativisticRenderer Observer => observer;
        public bool InterfaceVisible { get => visible; set => visible=value; }

        private void Start()
        {
#if UNITY_EDITOR
            var simulator=FindObjectOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>();
            if(simulator!=null)simulator.gameObject.SetActive(false);
#endif
            Locate(0,0);
        }

        public void Locate(int radiusIndex,int orientation)
        {
            index=Mathf.Clamp(radiusIndex,0,ObservationRadii.Length-1);
            SetPose(ObservationRadii[index],orientation);
        }

        public void SetPose(float radius,int orientation)
        {
            direction=Mathf.Clamp(orientation,0,3);
            Vector3 origin=new Vector3(0,.285f,-.9585f).normalized*radius;
            Vector3 outward=origin.normalized;
            Vector3 toward=-outward;
            if(direction==1)toward=outward;
            if(direction==2)toward=(outward*.24f+Vector3.right).normalized;
            if(direction==3)toward=(Vector3.up+Vector3.right*.15f).normalized;
            observer.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(toward,Vector3.up));
            UpdatePath();
        }

        private void Update()
        {
            var keys=Keyboard.current;
            if(keys==null)return;
            if(keys.escapeKey.wasPressedThisFrame)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("00_Bootstrap");
                return;
            }
            if(keys.digit1Key.wasPressedThisFrame)observer.Select(RelativisticRenderer.View.Scingularity);
            if(keys.digit2Key.wasPressedThisFrame)observer.Select(RelativisticRenderer.View.Legacy);
            if(keys.digit3Key.wasPressedThisFrame)observer.Select(RelativisticRenderer.View.Relativistic);
            if(keys.pageDownKey.wasPressedThisFrame)Locate(index+1,direction);
            if(keys.pageUpKey.wasPressedThisFrame)Locate(index-1,direction);
            if(keys.rightArrowKey.wasPressedThisFrame)Locate(index,(direction+1)%4);
            if(keys.leftArrowKey.wasPressedThisFrame)Locate(index,(direction+3)%4);
            if(keys.tabKey.wasPressedThisFrame)visible=!visible;
            if(keys.pKey.wasPressedThisFrame)observer.ChangeProfile(1);
            if(keys.oKey.wasPressedThisFrame){observer.LabStationary=!observer.LabStationary;UpdatePath();}
            if(keys.lKey.wasPressedThisFrame)observer.Curved=!observer.Curved;
            if(keys.dKey.wasPressedThisFrame)observer.Disk=!observer.Disk;
            if(keys.iKey.wasPressedThisFrame)observer.Secondary=!observer.Secondary;
            if(keys.cKey.wasPressedThisFrame)observer.Spectral=!observer.Spectral;
            if(keys.aKey.wasPressedThisFrame){observer.Aberration=!observer.Aberration;UpdatePath();}
            if(keys.tKey.wasPressedThisFrame){pathVisible=!pathVisible;UpdatePath();}
            if(keys.mKey.wasPressedThisFrame)mass=(mass+1)%Masses.Length;
            if(keys.spaceKey.wasPressedThisFrame)observer.AnimateLab=!observer.AnimateLab;
            if(keys.bKey.wasPressedThisFrame)
            {
                observer.NasaBenchmark=!observer.NasaBenchmark;
                Locate(0,0);
                if(observer.NasaBenchmark)SetPose(10.04f,0);
            }
        }

        private void UpdatePath()
        {
            if(path==null)return;
            path.enabled=pathVisible;
            if(!pathVisible)return;
            var points=new System.Collections.Generic.List<OpticalVector>();
            Vector3 ray=(observer.transform.forward+observer.transform.up*.14f-observer.transform.right*.20f).normalized;
            var result=PainleveOptics.Trace(PainleveOptics.CameraRay(ToOptical(observer.LocalPosition),ToOptical(ray),observer.Stationary),points:points);
            path.positionCount=points.Count;
            for(int i=0;i<points.Count;i++)path.SetPosition(i,new Vector3((float)points[i].X,(float)points[i].Y,(float)points[i].Z));
            raySummary=$"Rayo CPU · frontera {result.Boundary} · r mínimo {result.ClosestRadius:0.000} rS";
        }

        public static OpticalVector ToOptical(Vector3 v) => new OpticalVector(v.x,v.y,v.z);

        private void OnGUI()
        {
            if(!visible)return;
            string[] labels={"A · Scingularity","B · Campo visual V0.4","C · Geodésicas nulas"};
            string[] directions={"hacia el centro","hacia fuera","lateral","elevada"};
            GUILayout.BeginArea(new Rect(15,15,570,270),GUI.skin.box);
            GUILayout.Label("CAPERS  /  LABORATORIO RELATIVISTA");
            GUILayout.Label($"{labels[(int)observer.Mode]}  |  {observer.ProfileName}  |  {observer.Radius:0.00} rS  |  {directions[direction]}");
            GUILayout.Label(observer.Stationary?"Observador estático exterior":"Marco de caída radial E=1");
            if(!observer.FullModel)GUILayout.Label("DEMOSTRACIÓN PARCIAL · efectos deshabilitados");
            double selectedMass=observer.NasaBenchmark?4.3e6:Masses[mass];
            double rs=selectedMass*PainleveOptics.SolarRadiusMetres;
            double tides=System.Math.Pow(PainleveOptics.LightSpeed/rs,2)*InfallTrajectory.RelativeRadialTide(observer.Radius);
            GUILayout.Label($"M ilustrativa {selectedMass:G} M☉   rS {rs/1000:G4} km   τ horizonte→r=0 {2*rs/(3*PainleveOptics.LightSpeed):G4} s");
            if(observer.NasaBenchmark)GUILayout.Label("Referencia NASA · Disco 3–12,5 rS · Schwarzschild");
            GUILayout.Label($"Gradiente radial de marea {tides:G4} s⁻²  |  r fotones 1,5 rS  |  b crítico 2,598 rS");
            GUILayout.Label("1–3 comparativa · RePág/AvPág radios · flechas orientación · Tab ocultar");
            GUILayout.Label("P calidad · O observador · M masa · T rayo CPU");
            GUILayout.Label("L lente · D disco · I secundarias · C corrimiento · A aberración");
            GUILayout.Label("B referencia NASA · Espacio animar disco · Esc inicio");
            if(pathVisible)GUILayout.Label(raySummary);
            GUILayout.EndArea();
        }
    }
}
