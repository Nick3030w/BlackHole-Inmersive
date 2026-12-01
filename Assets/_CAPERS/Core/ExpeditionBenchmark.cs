using System;
using System.Collections;
using Capers.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Capers.Core
{
    public sealed class ExpeditionBenchmark : MonoBehaviour
    {
        private const int SampleCount = 180;
        private readonly FrameTiming[] latest = new FrameTiming[1];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Register()
        {
            if (!Debug.isDebugBuild || Application.isEditor ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-capers-benchmark") < 0) return;
            var benchmark = new GameObject("CAPERS Development Benchmark", typeof(ExpeditionBenchmark));
            DontDestroyOnLoad(benchmark);
        }

        private IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Application.runInBackground = true;

            yield return SceneManager.LoadSceneAsync("03_EventHorizon");
            yield return new WaitForSecondsRealtime(1.1f);
            var expedition = FindObjectOfType<BlackHoleExpeditionDirector>();
            var mission = FindObjectOfType<ExperienceDirector>();
            var encounter = FindObjectOfType<EventHorizonEncounter>();
            expedition.Select(2);
            Debug.Log($"[CAPERS PERF] {Screen.width}x{Screen.height} {QualitySettings.names[QualitySettings.GetQualityLevel()]} "
                + $"{SystemInfo.processorType} / {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType}; "
                + "VSync=0; 45 warm-up + 180 frames; uncapped; static viewpoints");
            yield return Measure("Exterior");

            expedition.ToggleDive();
            for (int i = 0; i < 1200 && !expedition.HasCrossed; i++) expedition.Advance(.1f);
            if (!expedition.HasCrossed)
            {
                Debug.LogError("[CAPERS PERF] No se alcanzó el interior.");
                Application.Quit(1);
                yield break;
            }

            mission.SetPause(true);
            // Freeze presentation internally and hide the pause overlay for the benchmark.
            mission.GetComponent<UI.PauseMenu>().enabled = false;
            encounter.enabled = false;
            Camera.main.transform.rotation = Quaternion.LookRotation(Camera.main.transform.position.normalized, Vector3.up);
            yield return Measure("Interior");
            Application.Quit(0);
        }

        private IEnumerator Measure(string label)
        {
            var total = new double[SampleCount];
            var cpu = new double[SampleCount];
            var gpu = new double[SampleCount];
            int cpuCount = 0, gpuCount = 0;
            for (int i = -45; i < SampleCount; i++)
            {
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if (i < 0) continue;
                total[i] = Time.unscaledDeltaTime * 1000;
                if (FrameTimingManager.GetLatestTimings(1, latest) == 0) continue;
                if (latest[0].cpuFrameTime > 0) cpu[cpuCount++] = latest[0].cpuFrameTime;
                if (latest[0].gpuFrameTime > 0) gpu[gpuCount++] = latest[0].gpuFrameTime;
            }
            Debug.Log($"[CAPERS PERF] {label}: frame {Summary(total, SampleCount)} | CPU {Summary(cpu, cpuCount)} | GPU {Summary(gpu, gpuCount)}");
        }

        private static string Summary(double[] data, int count)
        {
            if (count == 0) return "no disponible";
            Array.Sort(data, 0, count);
            return FormattableString.Invariant(
                $"p50={data[(count - 1) / 2]:0.00} ms p95={data[(int)Math.Ceiling(count * .95) - 1]:0.00} ms pico={data[count - 1]:0.00} ms (n={count})");
        }
    }
}
