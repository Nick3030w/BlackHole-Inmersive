using Capers.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Capers.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class RelativisticRenderer : MonoBehaviour
    {
        public enum View { Scingularity, Legacy, Relativistic }
        [SerializeField] private RelativisticQuality quality;
        [SerializeField] private Material transportTemplate;
        [SerializeField] private Material engineTwoTemplate;
        [SerializeField] private Material displayTemplate;
        [SerializeField] private Material labLegacyTemplate;
        [SerializeField] private Material labOriginalLens;
        [SerializeField] private Material labV04Lens;
        [SerializeField] private Renderer lens;
        [SerializeField] private Transform center;
        [SerializeField] private BlackHoleExpeditionDirector expedition;
        [SerializeField] private BlackHoleInteriorRenderer legacy;
        [SerializeField] private View view = View.Relativistic;
        [SerializeField, Range(0,3)] private int profile = 1;
        [SerializeField, Min(3)] private float diskInner = 3;
        [SerializeField, Min(3.1f)] private float diskOuter = 16;
        [SerializeField, Range(1000,22000)] private float diskTemperature = 8300;
        [SerializeField, Range(.25f,4)] private float exposure = 1.07f;

        public bool Curved { get; set; } = true;
        public bool Disk { get; set; } = true;
        public bool Secondary { get; set; } = true;
        public bool Spectral { get; set; } = true;
        public bool Aberration { get; set; } = true;
        public bool LabStationary { get; set; }
        public bool AnimateLab { get; set; }
        public bool NasaBenchmark { get; set; }
        public bool Hybrid { get; set; } = true;
        public bool PostProcessing { get; set; } = true;
        public bool EngineTwo { get; private set; }
        public Vector3? OrbitalBeta { get; set; }
        public View Mode => view;
        public float Exposure { get => exposure; set => exposure = value; }
        public int ProfileIndex => profile;
        public string ProfileName => quality.Get(profile).name;
        public bool Supported => trace != null;
        public int TargetWidth { get; private set; }
        public int TargetHeight { get; private set; }
        public bool PhysicalActive => installed && view==View.Relativistic;
        public float Radius => LocalPosition.magnitude;
        public Vector3 LocalPosition => transform.position-center.position;
        public bool Stationary => Radius>1.0001f && Aberration &&
            (expedition==null?LabStationary:!expedition.IsGuided&&!expedition.HasCrossed);
        public bool FullModel => Curved && Disk && Secondary && Spectral && Aberration;

        private static readonly int Rays = Shader.PropertyToID("_CapersRays");
        private static readonly int Glow = Shader.PropertyToID("_CapersGlow");
        private static readonly int LegacySource = Shader.PropertyToID("_CapersLegacySource");
        private Camera eye;
        private Material trace, display, labLegacy;
        private Material traceTwo;
        private CommandBuffer commands;
        private CameraEvent hook;
        private bool installed;
        private int lastKey;
        private float staticBoost;

        private void Awake()
        {
            eye=GetComponent<Camera>();
            staticBoost=Stationary?1:0;
            if(transportTemplate!=null&&transportTemplate.shader.isSupported&&displayTemplate!=null&&
                displayTemplate.shader.isSupported&&SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf))
            {
                trace=new Material(transportTemplate);
                display=new Material(displayTemplate);
            }
            if(labLegacyTemplate!=null)labLegacy=new Material(labLegacyTemplate);
            if(engineTwoTemplate!=null&&engineTwoTemplate.shader.isSupported)traceTwo=new Material(engineTwoTemplate);
            commands=new CommandBuffer { name="CAPERS relativista" };
            Select(view);
        }

        public void Select(View next)
        {
            if(expedition!=null&&next==View.Scingularity) next=View.Legacy;
            if(next==View.Relativistic&&!Supported) next=View.Legacy;
            view=next;
            if(legacy!=null)
            {
                legacy.enabled=next!=View.Relativistic;
                if(!legacy.enabled)lens.enabled=false;
            }
            else
            {
                lens.enabled=next==View.Scingularity||next==View.Legacy&&Radius>6.8f;
                if(labOriginalLens!=null&&next==View.Scingularity)lens.sharedMaterial=labOriginalLens;
                if(labV04Lens!=null&&next==View.Legacy)lens.sharedMaterial=labV04Lens;
            }
            lastKey=0;
        }

        public void ChangeProfile(int step)
        {
            profile=(profile+step+quality.Count)%quality.Count;
            lastKey=0;
        }

        public void UseEngineTwo(bool value)
        {
            EngineTwo=value&&traceTwo!=null;
            lastKey=0;
        }

        private void LateUpdate()
        {
            Vector3 position=LocalPosition;
            staticBoost=position.sqrMagnitude<=1.0002f ? 0 :
                Mathf.MoveTowards(staticBoost,Stationary?1:0,Time.unscaledDeltaTime*1.5f);
            float fov=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
            Vector4 projection=new Vector4(eye.aspect*fov,fov,0,0);
            int width=eye.pixelWidth,height=eye.pixelHeight;
            if(view==View.Relativistic)
            {
                var settings=quality.Get(profile);
                width=Mathf.Max(16,Mathf.RoundToInt(width*settings.scale));
                height=Mathf.Max(16,Mathf.RoundToInt(height*settings.scale));
                SetupTrace(EngineTwo?traceTwo:trace,settings,projection,0);
                display.SetFloat("_Exposure",exposure);
                display.SetFloat("_PostEnabled",PostProcessing?1:0);
            }
            else if(view==View.Legacy && labLegacy!=null)
            {
                float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,6.8f,position.magnitude));
                lens.enabled=blend<.999f;
                labLegacy.SetVector("_Projection",projection);
                labLegacy.SetMatrix("_ViewToWorld",transform.localToWorldMatrix);
                labLegacy.SetVector("_Outward",position.normalized);
                labLegacy.SetVector("_Model",new Vector4(position.magnitude,blend,0,0));
            }

            int key=((int)view+1)*1024199+width*643+height*17;
            if(key==lastKey)return;
            lastKey=key;
            RemoveCommands();
            commands.Clear();
            TargetWidth=width;TargetHeight=height;
            if(view==View.Relativistic)
            {
                hook=CameraEvent.BeforeForwardAlpha;
                commands.GetTemporaryRT(Rays,width,height,0,FilterMode.Bilinear,RenderTextureFormat.ARGBHalf);
                commands.GetTemporaryRT(Glow,Mathf.Max(4,width/4),Mathf.Max(4,height/4),0,FilterMode.Bilinear,RenderTextureFormat.ARGBHalf);
                commands.Blit(BuiltinRenderTextureType.None,Rays,EngineTwo?traceTwo:trace,0);
                commands.Blit(Rays,Glow,display,0);
                commands.SetGlobalTexture(Glow,Glow);
                commands.Blit(Rays,BuiltinRenderTextureType.CameraTarget,display,1);
                commands.ReleaseTemporaryRT(Glow);
                commands.ReleaseTemporaryRT(Rays);
            }
            else if(view==View.Legacy&&labLegacy!=null)
            {
                hook=CameraEvent.AfterForwardAlpha;
                commands.GetTemporaryRT(LegacySource,width,height,0,FilterMode.Bilinear,RenderTextureFormat.ARGBHalf);
                commands.Blit(BuiltinRenderTextureType.CameraTarget,LegacySource);
                commands.Blit(LegacySource,BuiltinRenderTextureType.CameraTarget,labLegacy,0);
                commands.ReleaseTemporaryRT(LegacySource);
            }
            else return;
            eye.AddCommandBuffer(hook,commands);
            installed=true;
        }

        private void SetupTrace(Material target,RelativisticQuality.Profile settings,Vector4 projection,float diagnostic)
        {
            Vector3 x=LocalPosition;
            float boost=expedition!=null&&diagnostic<.5f ? staticBoost : (Stationary?1:0);
            target.SetVector("_CameraPosition",new Vector4(x.x,x.y,x.z,boost));
            target.SetMatrix("_Orientation",transform.localToWorldMatrix);
            target.SetVector("_Projection",projection);
            target.SetVector("_Solver",new Vector4(settings.steps,settings.radialStep,settings.fourthOrder?1:0,diagnostic));
            target.SetVector("_Physics",new Vector4(Curved?1:0,Disk?1:0,Secondary?1:0,Spectral?1:0));
            float phase = expedition == null && !AnimateLab ? 0 : Time.unscaledTime;
            target.SetVector("_Disc",new Vector4(NasaBenchmark ? 3f : diskInner,
                NasaBenchmark ? 12.5f : diskOuter,diskTemperature,phase));
            target.SetFloat("_SkyMip",settings.skyMip);
            if(EngineTwo)
            {
                target.SetFloat("_Hybrid",Hybrid?1:0);
                target.SetFloat("_Footprint",2*projection.y/Mathf.Max(64,eye.pixelHeight*settings.scale));
                target.SetFloat("_PointGain",.58f);
                target.SetFloat("_FilamentMix",1);
                target.SetFloat("_ObserverOverride",OrbitalBeta.HasValue?1:0);
                target.SetVector("_ObserverBeta",OrbitalBeta.GetValueOrDefault());
            }
        }

        public Color[] Diagnose(int width,int height,int testProfile)
        {
            var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
            var prior=RenderTexture.active;
            var pixels=new Texture2D(width,height,TextureFormat.RGBAFloat,false,true);
            var probe=new Material(EngineTwo?engineTwoTemplate:transportTemplate);
            try
            {
                float fov=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
                SetupTrace(probe,quality.Get(testProfile),new Vector4(eye.aspect*fov,fov,0,0),1);
                Graphics.Blit(null,target,probe);
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,width,height),0,0,false);
                return pixels.GetPixels();
            }
            finally
            {
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(target);
                Destroy(pixels);
                Destroy(probe);
            }
        }

        private void RemoveCommands()
        {
            if(installed)eye.RemoveCommandBuffer(hook,commands);
            installed=false;
        }

        private void OnDisable()
        {
            RemoveCommands();
            lastKey=0;
        }

        private void OnDestroy()
        {
            RemoveCommands();
            if(commands!=null)commands.Release();
            if(trace!=null)Destroy(trace);
            if(traceTwo!=null)Destroy(traceTwo);
            if(display!=null)Destroy(display);
            if(labLegacy!=null)Destroy(labLegacy);
        }
    }
}
