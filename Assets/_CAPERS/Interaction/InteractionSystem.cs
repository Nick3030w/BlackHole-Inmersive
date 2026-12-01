using UnityEngine;

namespace Capers.Interaction
{
    public sealed class InteractionSystem : MonoBehaviour
    {
        [SerializeField] private Camera eyes;
        [SerializeField] private float reach = 3.8f;

        public MissionTerminal Target()
        {
            if (Physics.Raycast(eyes.transform.position, eyes.transform.forward, out RaycastHit hit, reach))
                return hit.collider.GetComponentInParent<MissionTerminal>();
            return null;
        }

        public bool Interact()
        {
            MissionTerminal terminal = Target();
            if (terminal == null) return false;
            terminal.Activate();
            return true;
        }
    }
}
