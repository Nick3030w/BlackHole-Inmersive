using Capers.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Capers.Interaction
{
    public sealed class DesktopInputAdapter : MonoBehaviour
    {
        [SerializeField] private ExperienceDirector director;
        [SerializeField] private InteractionSystem interaction;
        [SerializeField] private MonoBehaviour chapterActions;
        [SerializeField] private SpaceExplorerController explorer;
        [SerializeField] private BlackHoleExpeditionDirector expedition;
        private bool? pointerVisible;

        private void Start()
        {
            if (director.Player == null)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
#if UNITY_EDITOR
            var simulator = FindObjectOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>();
            if (simulator != null) simulator.gameObject.SetActive(false);
#endif
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || director.Busy) return;
            if (keys.escapeKey.wasPressedThisFrame && director.Current.Index > 0) director.SetPause(!director.Paused);
            if (explorer != null)
            {
                bool show = expedition.ShowPointer;
                if (pointerVisible != show)
                {
                    pointerVisible = show;
                    Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
                    Cursor.visible = show;
                }
                if (!show) UpdateExplorer(keys);
            }
            if (director.Paused) return;
            if (keys.vKey.wasPressedThisFrame && chapterActions is Capers.Presentation.EventHorizonEncounter encounter)
                encounter.ToggleRender();
            if (director.Player != null)
            {
                Vector2 direction = new Vector2(Axis(keys.dKey.isPressed, keys.aKey.isPressed), Axis(keys.wKey.isPressed, keys.sKey.isPressed));
                director.Player.Step(Vector2.ClampMagnitude(direction, 1), Mouse.current?.delta.ReadValue() ?? Vector2.zero, Time.deltaTime);
            }

            if (keys.eKey.wasPressedThisFrame && interaction != null) interaction.Interact();
            if (!(chapterActions is IJourneyActions actions)) return;
            if ((explorer == null && keys.eKey.wasPressedThisFrame) || keys.spaceKey.wasPressedThisFrame) actions.Primary();
            if (keys.leftArrowKey.wasPressedThisFrame) actions.Adjust(-1);
            if (keys.rightArrowKey.wasPressedThisFrame) actions.Adjust(1);
            if (keys.digit1Key.wasPressedThisFrame) actions.Select(0);
            if (keys.digit2Key.wasPressedThisFrame) actions.Select(1);
            if (keys.digit3Key.wasPressedThisFrame) actions.Select(2);
            if (keys.mKey.wasPressedThisFrame) actions.Secondary();
            if (keys.rKey.wasPressedThisFrame) actions.ResetAction();
            if (keys.tabKey.wasPressedThisFrame) actions.Finish();
        }

        private void UpdateExplorer(Keyboard keys)
        {
            if (keys.gKey.wasPressedThisFrame) expedition.ToggleDive();
            if (keys.lKey.wasPressedThisFrame) expedition.NarrateLensing();
            explorer.Look(Mouse.current?.delta.ReadValue() ?? Vector2.zero);
            Vector3 direction = new Vector3(Axis(keys.dKey.isPressed, keys.aKey.isPressed),
                Axis(keys.eKey.isPressed, keys.qKey.isPressed), Axis(keys.wKey.isPressed, keys.sKey.isPressed));
            if (direction.sqrMagnitude > 0) expedition.BeginFreeMovement();
            if (expedition.CanTranslate)
                explorer.Move(direction, keys.shiftKey.isPressed, keys.ctrlKey.isPressed,
                    keys.fKey.isPressed, Time.unscaledDeltaTime);
        }

        private static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
