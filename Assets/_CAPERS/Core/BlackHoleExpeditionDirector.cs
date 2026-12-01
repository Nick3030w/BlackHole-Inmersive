using System;
using Capers.Interaction;
using Capers.Presentation;
using Capers.Simulation;
using UnityEngine;
using UnityEngine.Events;

namespace Capers.Core
{
    public enum ExpeditionPhase
    {
        Arrival, FreeExploration, AccretionObservation, PhotonSphereApproach, HorizonApproach,
        HorizonCrossing, InteriorDescent, TidalForces, ModelLimit, MissionDebrief
    }

    public sealed class BlackHoleExpeditionDirector : MonoBehaviour
    {
        private const float Entry = 8.0f;
        private static readonly float[] Duration = { 11.5f, 0, 13, 13, 22, 18, 12, 13, 14, 0 };
        private static readonly double[] EndRadius = { 0, 0, 5.5, 1.5, 1.06, .91, .64, InfallTrajectory.MinimumRadius, InfallTrajectory.MinimumRadius, InfallTrajectory.MinimumRadius };
        [SerializeField] private ExperienceDirector mission;
        [SerializeField] private SpaceExplorerController explorer;
        [SerializeField] private ObservationStations stations;
        [SerializeField] private Transform center;
        [SerializeField] private EventHorizonEncounter encounter;
        [SerializeField] private UnityEvent<int> narrate = new UnityEvent<int>();
        [SerializeField] private UnityEvent stopVoice = new UnityEvent();
        private Vector3 radial;
        private float entryRadius;
        private float stageTime;
        private double phaseStartTime;
        private double phaseEndTime;
        private bool crossingNarrated;
        private bool approachNarrated;
        private float retreatTime;
        private float retreatRadius;
        public ExpeditionPhase Phase { get; private set; }
        public bool HasCrossed { get; private set; }
        public int Observed { get; private set; }
        public double ProperTime { get; private set; }
        public float Radius => explorer.Radius;
        public bool CanTranslate => Phase == ExpeditionPhase.FreeExploration && retreatTime <= 0;
        public bool IsGuided => Phase >= ExpeditionPhase.AccretionObservation && Phase < ExpeditionPhase.MissionDebrief;
        public bool ShowPointer => mission.Paused || encounter.Summary;
        public float EndFade => Phase == ExpeditionPhase.ModelLimit
            ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Duration[8] - 2.2f, Duration[8], stageTime)) : 0;
        public UnityEvent<int> Narrate => narrate;
        public UnityEvent StopVoice => stopVoice;

        private void Start()
        {
            stations.Select(0);
            radial = (explorer.Position - center.position).normalized;
            entryRadius = explorer.Radius;
            explorer.Place(radial, entryRadius * 1.65f);
            Enter(ExpeditionPhase.Arrival, 0);
        }

        private void Update()
        {
            if (!mission.Paused && !mission.Busy && !encounter.Summary) Advance(Time.unscaledDeltaTime);
        }

        public void Advance(float elapsed)
        {
            if (retreatTime > 0)
            {
                retreatTime = Mathf.Max(0, retreatTime - elapsed);
                explorer.Place(radial, Mathf.Lerp(retreatRadius, explorer.MinimumRadius + .3f,
                    Mathf.SmoothStep(0, 1, 1 - retreatTime / 1.5f)));
                explorer.NavigationEnabled = CanTranslate;
                return;
            }
            if (Phase == ExpeditionPhase.FreeExploration || Phase == ExpeditionPhase.MissionDebrief || elapsed <= 0) return;
            stageTime = Mathf.Min(stageTime + elapsed, Duration[(int)Phase]);
            float t = stageTime / Duration[(int)Phase];
            if (Phase == ExpeditionPhase.Arrival)
            {
                explorer.Place(radial, Mathf.Lerp(entryRadius * 1.65f, entryRadius, Mathf.SmoothStep(0, 1, t)));
            }
            else if (Phase < ExpeditionPhase.ModelLimit)
            {
                float fraction = t;
                if (Phase == ExpeditionPhase.AccretionObservation)
                {
                    const float positioning = .32f;
                    if (t < positioning)
                    {
                        explorer.Place(radial, Mathf.Lerp(entryRadius, Entry, Mathf.SmoothStep(0, 1, t / positioning)));
                        return;
                    }
                    fraction = Mathf.InverseLerp(positioning, 1, t);
                }
                ProperTime = phaseStartTime + (phaseEndTime - phaseStartTime) * fraction;
                float r = (float)InfallTrajectory.Radius(Entry, ProperTime);
                explorer.Place(radial, r);
                if (Phase == ExpeditionPhase.HorizonApproach && !approachNarrated && t >= .45f)
                {
                    approachNarrated = true;
                    narrate.Invoke(5);
                }
                if (Phase == ExpeditionPhase.HorizonCrossing && !HasCrossed && r <= 1)
                {
                    HasCrossed = true;
                    if (!crossingNarrated) narrate.Invoke(6);
                    crossingNarrated = true;
                }
            }

            if (t < 1) return;
            switch (Phase)
            {
                case ExpeditionPhase.Arrival: Enter(ExpeditionPhase.FreeExploration, 1); break;
                case ExpeditionPhase.AccretionObservation: Enter(ExpeditionPhase.PhotonSphereApproach, 3); break;
                case ExpeditionPhase.PhotonSphereApproach: Enter(ExpeditionPhase.HorizonApproach, 4); break;
                case ExpeditionPhase.HorizonApproach: Enter(ExpeditionPhase.HorizonCrossing); break;
                case ExpeditionPhase.HorizonCrossing: Enter(ExpeditionPhase.InteriorDescent, 7); break;
                case ExpeditionPhase.InteriorDescent: Enter(ExpeditionPhase.TidalForces, 8); break;
                case ExpeditionPhase.TidalForces: Enter(ExpeditionPhase.ModelLimit, 9); break;
                case ExpeditionPhase.ModelLimit:
                    Enter(ExpeditionPhase.MissionDebrief);
                    encounter.OpenDebrief();
                    break;
            }
        }

        public void ToggleDive()
        {
            if (mission.Paused || mission.Busy || encounter.Summary || HasCrossed || retreatTime > 0) return;
            if (IsGuided)
            {
                stopVoice.Invoke();
                retreatRadius = explorer.Radius;
                if (retreatRadius < explorer.MinimumRadius) retreatTime = 1.5f;
                ProperTime = 0;
                Enter(ExpeditionPhase.FreeExploration);
                return;
            }

            radial = (explorer.Position - center.position).normalized;
            entryRadius = explorer.Radius;
            ProperTime = 0;
            approachNarrated = crossingNarrated = false;
            explorer.Stop();
            Enter(ExpeditionPhase.AccretionObservation, 2);
        }

        public bool Select(int index)
        {
            if (HasCrossed || IsGuided) return false;
            retreatTime = 0;
            stations.Select(index);
            explorer.Stop();
            Enter(ExpeditionPhase.FreeExploration);
            return true;
        }

        public void BeginFreeMovement()
        {
            if (Phase == ExpeditionPhase.Arrival) Enter(ExpeditionPhase.FreeExploration);
        }

        public void RestartExploration()
        {
            stopVoice.Invoke();
            HasCrossed = approachNarrated = crossingNarrated = false;
            retreatTime = 0;
            ProperTime = 0;
            Observed = 0;
            stations.Select(0);
            explorer.Stop();
            Enter(ExpeditionPhase.FreeExploration);
            encounter.CloseDebrief();
            encounter.ResetAction();
        }

        public void NarrateLensing() { if (CanTranslate && !encounter.Summary) narrate.Invoke(1); }

        private void Enter(ExpeditionPhase next, int cue = -1)
        {
            Phase = next;
            explorer.NavigationEnabled = CanTranslate;
            Observed |= 1 << (int)next;
            stageTime = 0;
            phaseStartTime = ProperTime;
            if (next >= ExpeditionPhase.AccretionObservation && next <= ExpeditionPhase.TidalForces)
                phaseEndTime = InfallTrajectory.ProperDuration(Entry, EndRadius[(int)next]);
            if (cue >= 0) narrate.Invoke(cue);
        }
    }
}
