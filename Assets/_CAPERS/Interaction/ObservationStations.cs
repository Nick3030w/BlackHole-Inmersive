using UnityEngine;

namespace Capers.Interaction
{
    public sealed class ObservationStations : MonoBehaviour
    {
        [SerializeField] private Camera observer;
        [SerializeField] private Transform[] viewpoints;

        public int Selected { get; private set; }

        public void Select(int index)
        {
            if (index < 0 || index >= viewpoints.Length)
                return;

            Transform viewpoint = viewpoints[index];
            observer.transform.SetPositionAndRotation(viewpoint.position, viewpoint.rotation);
            Selected = index;
        }
    }
}
