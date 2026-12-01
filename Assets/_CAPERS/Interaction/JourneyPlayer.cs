using UnityEngine;
using UnityEngine.InputSystem;

namespace Capers.Interaction
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class JourneyPlayer : MonoBehaviour
    {
        [SerializeField] private Camera eyes;
        [SerializeField] private float speed = 4.8f;
        [SerializeField] private float sensitivity = 0.14f;
        [SerializeField] private bool walk = true;
        private CharacterController body;
        private float pitch;
        private float fall;
        private bool paused;

        public Camera Eyes => eyes;
        public float Sensitivity { get => sensitivity; set => sensitivity = value; }
        public bool Walking => walk;
        public bool Grounded => body.isGrounded;

        private void Awake()
        {
            body = GetComponent<CharacterController>();
        }

        private void Start() => SetPaused(false);

        public void SetPaused(bool value)
        {
            paused = value;
            Cursor.lockState = walk && !paused ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !walk || paused;
        }

        public void Teleport(Vector3 point, Quaternion heading)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(point, heading);
            eyes.transform.localRotation = Quaternion.identity;
            pitch = fall = 0;
            body.enabled = walk;
        }

        public void Step(Vector2 movement, Vector2 look, float dt)
        {
            if (paused || !walk || !body.enabled) return;
            transform.Rotate(Vector3.up, look.x * sensitivity);
            pitch = Mathf.Clamp(pitch - look.y * sensitivity, -82f, 82f);
            eyes.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            fall = body.isGrounded && fall < 0 ? -2f : Mathf.Max(-24f, fall - 19.6f * dt);
            Vector3 motion = transform.TransformDirection(new Vector3(movement.x, 0, movement.y)) * speed;
            body.Move((motion + Vector3.up * fall) * dt);
        }

        public void Aim(Vector3 point)
        {
            eyes.transform.rotation = Quaternion.LookRotation(point - eyes.transform.position);
        }
    }
}
