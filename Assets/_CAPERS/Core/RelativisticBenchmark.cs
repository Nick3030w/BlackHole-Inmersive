using System;
using System.Collections;
using System.IO;
using Capers.Presentation;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace Capers.Core
{
    public sealed class RelativisticBenchmark : MonoBehaviour
    {
        private const int Count = 100;
        private readonly FrameTiming[] timing = new FrameTiming[1];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Register()
        {
            string[] args=Environment.GetCommandLineArgs();
            if (Application.isEditor || !Debug.isDebugBuild ||
                (Array.IndexOf(args, "-capers-v05-bench") < 0 && Array.IndexOf(args,"-capers-v06-bench")<0)) return;
            DontDestroyOnLoad(new GameObject("CAPERS V05 benchmark",typeof(RelativisticBenchmark)));
        }

        private IEnumerator Start()
        {
            Application.runInBackground=true;
            Application.targetFrameRate=-1;
            QualitySettings.vSyncCount=0;
            yield return SceneManager.LoadSceneAsync("04_RelativisticRenderLab");
            yield return new WaitForSecondsRealtime(.8f);
            var lab=FindObjectOfType<RelativisticLab>();
            var observer=lab.Observer;
            lab.InterfaceVisible=false;
            lab.Locate(0,0);
            Debug.Log($"[V05] {Screen.width}x{Screen.height}; {QualitySettings.names[QualitySettings.GetQualityLevel()]}; "
                + $"{SystemInfo.processorType}; {SystemInfo.graphicsDeviceName}; {SystemInfo.graphicsDeviceType}; "
                + $"VSync={QualitySettings.vSyncCount}; active window={Application.isFocused}; 36 warmup + {Count} samples");

            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-capers-v06-bench")>=0)
            {
                yield return CompareV06(lab);
                Application.Quit(0);
                yield break;
            }

            observer.Select(RelativisticRenderer.View.Scingularity);
            yield return Sample("A exterior",lab);
            observer.Select(RelativisticRenderer.View.Legacy);
            yield return Sample("B exterior",lab);

            observer.Select(RelativisticRenderer.View.Relativistic);
            if(!observer.Supported)
            {
                Debug.LogError("[V05] Relativistic pass not supported.");
                Application.Quit(1);
                yield break;
            }

            if(Screen.width<=1920)
            {
                for(int i=0;i<4;i++)
                {
                    observer.ChangeProfile(i-observer.ProfileIndex);
                    yield return Sample("C exterior",lab);
                }
            }
            else yield return Sample("C exterior",lab);

            observer.ChangeProfile(1-observer.ProfileIndex);
            lab.Locate(8,2);
            yield return Sample("C interior",lab);
            ScreenCapture.CaptureScreenshot(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                $"Benchmark-{Screen.width}x{Screen.height}-interior.png"));
            yield return Sample("C descenso",lab,true);
            Application.Quit(0);
        }

        private IEnumerator CompareV06(RelativisticLab lab)
        {
            var renderer=lab.Observer;
            renderer.NasaBenchmark=true;
            renderer.Select(RelativisticRenderer.View.Relativistic);
            lab.Locate(8,1);
            yield return Sample("V0.5 directo, interior hacia fuera",lab);
            renderer.UseEngineTwo(true);
            if(!renderer.EngineTwo)Debug.LogError("Engine 2 no está disponible.");
            renderer.Hybrid=false;
            yield return Sample("V0.6 directo, interior hacia fuera",lab);
            renderer.Hybrid=true;
            yield return Sample("V0.6 híbrido, interior hacia fuera",lab);
            lab.Locate(0,0);
            renderer.Hybrid=false;
            yield return Sample("V0.6 directo, exterior hacia el disco",lab);
            renderer.Hybrid=true;
            yield return Sample("V0.6 híbrido, exterior hacia el disco",lab);
            yield return Sample("V0.6 híbrido, cruce y descenso",lab,true);
        }

        private IEnumerator Sample(string label,RelativisticLab lab,bool motion=false)
        {
            var observer=lab.Observer;
            var frames=new double[Count];var cpu=new double[Count];var gpu=new double[Count];
            int c=0,g=0;
            ulong prior=0;
            for(int i=-36;i<Count;i++)
            {
                if(motion)lab.SetPose(Mathf.Lerp(3.2f,.28f,Mathf.Clamp01(i/(Count-1f))),2);
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if(i<0)continue;
                frames[i]=Time.unscaledDeltaTime*1000;
                if(FrameTimingManager.GetLatestTimings(1,timing)==0)continue;
                FrameTiming t=timing[0];
                if(t.frameStartTimestamp!=0&&t.frameStartTimestamp==prior)continue;
                prior=t.frameStartTimestamp;
                if(t.cpuFrameTime>0)cpu[c++]=t.cpuFrameTime;
                if(t.gpuFrameTime>0)gpu[g++]=t.gpuFrameTime;
            }

            long bytes=observer.PhysicalActive?(long)observer.TargetWidth*observer.TargetHeight*8+
                (long)(observer.TargetWidth/4)*(observer.TargetHeight/4)*8:0;
            Debug.Log($"[V05] {label}; {observer.Mode}/{observer.ProfileName}; active C={observer.PhysicalActive}; "
                +$"{observer.TargetWidth}x{observer.TargetHeight}; frame {Stats(frames,Count)}; CPU {Stats(cpu,c)}; GPU {Stats(gpu,g)}; "
                +$"Unity allocated={Profiler.GetTotalAllocatedMemoryLong()/(1024*1024)} MiB; HDR RT estimate={bytes/1048576f:0.00} MiB");
        }

        private static string Stats(double[] data,int n)
        {
            if(n==0)return "no disponible";
            Array.Sort(data,0,n);
            return FormattableString.Invariant($"p50={data[(n-1)/2]:0.00} p95={data[(int)Math.Ceiling(n*.95)-1]:0.00} max={data[n-1]:0.00} ms (n={n})");
        }
    }
}
