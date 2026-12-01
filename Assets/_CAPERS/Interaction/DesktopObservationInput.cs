using Capers.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Capers.Interaction
{
    public sealed class DesktopObservationInput : MonoBehaviour
    {
        [SerializeField] private FirstContactBench experience;

#if UNITY_EDITOR
        private UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator editorSimulator;

        private void Start()
        {
            editorSimulator = FindObjectOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>();
            if (editorSimulator != null)
                editorSimulator.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (editorSimulator != null)
                editorSimulator.gameObject.SetActive(true);
        }
#endif

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null)
                return;

            Vector2 direction = new Vector2(
                Axis(keys.dKey.isPressed, keys.aKey.isPressed),
                Axis(keys.wKey.isPressed, keys.sKey.isPressed));
            Mouse mouse = Mouse.current;
            Vector2 look = mouse != null && mouse.rightButton.isPressed ? mouse.delta.ReadValue() : Vector2.zero;
            experience.Move(Vector2.ClampMagnitude(direction, 1f), look);
            if (keys.eKey.wasPressedThisFrame) experience.Interact();
            if (keys.digit1Key.wasPressedThisFrame) experience.SelectStation(0);
            if (keys.digit2Key.wasPressedThisFrame) experience.SelectStation(1);
            if (keys.digit3Key.wasPressedThisFrame) experience.SelectStation(2);
            if (keys.vKey.wasPressedThisFrame) experience.ToggleVisual();
            if (keys.mKey.wasPressedThisFrame) experience.ToggleMode();
            if (keys.spaceKey.wasPressedThisFrame) experience.EmitPulse();
            if (keys.rKey.wasPressedThisFrame) experience.ResetExperiment();
            if (keys.tabKey.wasPressedThisFrame) experience.ReturnToRoom();
        }

        private static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
