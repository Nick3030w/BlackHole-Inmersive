using UnityEngine;
using UnityEngine.Events;

namespace Capers.Interaction
{
    public sealed class MissionTerminal : MonoBehaviour
    {
        [SerializeField] private string prompt = "Usar terminal";
        [SerializeField] private UnityEvent activated = new UnityEvent();
        public string Prompt => prompt;
        public UnityEvent Activated => activated;
        public void Activate() => activated.Invoke();
    }
}
