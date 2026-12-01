using Capers.Interaction;
using Capers.Presentation;
using UnityEngine;

namespace Capers.Core
{
    public sealed class FirstContactBench : MonoBehaviour
    {
        [SerializeField] private ObservationStations stations;
        [SerializeField] private BlackHoleVisual visual;
        [SerializeField] private ScientificExperiment experiment;
        [SerializeField] private Camera observer;
        [SerializeField] private Transform roomEntry;
        [SerializeField] private Transform cinematicTerminal;
        [SerializeField] private Transform scientificTerminal;

        private Vector3 roomPosition;
        private float yaw;
        private float pitch;
        private float transition;
        private int selectedStation;
        private System.Action arrival;

        public bool InRoom { get; private set; } = true;
        public bool Scientific { get; private set; }
        public int Station => selectedStation;
        public bool Prototype => visual.UsesPrototype;
        public bool CanInteract => InRoom && DistanceToNearestTerminal < 2.15f;
        public string ExperimentStatus => experiment.Status;
        public float Fade => Mathf.Clamp01(transition / 0.28f);

        private float DistanceToNearestTerminal => Mathf.Min(
            Vector3.Distance(roomPosition, cinematicTerminal.position),
            Vector3.Distance(roomPosition, scientificTerminal.position));

        private void Start()
        {
            EnterRoom();
        }

        private void Update()
        {
            if (arrival != null)
            {
                transition += Time.unscaledDeltaTime;
                if (transition >= 0.28f)
                {
                    arrival();
                    arrival = null;
                }
            }
            else
            {
                transition = Mathf.Max(0f, transition - Time.unscaledDeltaTime);
            }
        }

        public void Move(Vector2 direction, Vector2 look)
        {
            if (!InRoom || arrival != null)
                return;

            yaw += look.x * 0.13f;
            pitch = Mathf.Clamp(pitch - look.y * 0.13f, -65f, 65f);
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            Vector3 next = roomPosition + heading * new Vector3(direction.x, 0f, direction.y) * (2.5f * Time.unscaledDeltaTime);
            next.x = Mathf.Clamp(next.x, roomEntry.position.x - 2.35f, roomEntry.position.x + 2.35f);
            next.z = Mathf.Clamp(next.z, roomEntry.position.z - 0.7f, roomEntry.position.z + 4.1f);
            roomPosition = next;
            observer.transform.SetPositionAndRotation(roomPosition, Quaternion.Euler(pitch, yaw, 0f));
        }

        public void Interact()
        {
            if (!CanInteract || arrival != null)
                return;

            bool science = Vector3.Distance(roomPosition, scientificTerminal.position)
                < Vector3.Distance(roomPosition, cinematicTerminal.position);
            SetMode(science);
            SelectStation(0);
        }

        public void SelectStation(int index)
        {
            if (index < 0 || index > 2)
                return;

            if (InRoom)
                BeginTransition(() => EnterObservation(index));
            else if (arrival == null)
                EnterObservation(index);
        }

        public void ReturnToRoom() => BeginTransition(EnterRoom);
        public void ToggleVisual() => visual.UsePrototype(!visual.UsesPrototype);
        public void ToggleMode() => SetMode(!Scientific);
        public void EmitPulse() { if (!InRoom && Scientific) experiment.Emit(); }
        public void ResetExperiment() => experiment.ResetExperiment();

        private void BeginTransition(System.Action action)
        {
            if (arrival == null)
                arrival = action;
        }

        private void SetMode(bool scientific)
        {
            Scientific = scientific;
            experiment.gameObject.SetActive(!InRoom && Scientific);
        }

        private void EnterObservation(int index)
        {
            InRoom = false;
            selectedStation = index;
            observer.farClipPlane = 150f;
            stations.Select(index);
            experiment.gameObject.SetActive(Scientific);
        }

        private void EnterRoom()
        {
            InRoom = true;
            roomPosition = roomEntry.position;
            yaw = roomEntry.eulerAngles.y;
            pitch = 0f;
            observer.farClipPlane = 45f;
            observer.transform.SetPositionAndRotation(roomPosition, roomEntry.rotation);
            experiment.gameObject.SetActive(false);
        }
    }
}
