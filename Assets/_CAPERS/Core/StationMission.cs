using UnityEngine;
using UnityEngine.Events;

namespace Capers.Core
{
    public sealed class StationMission : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Transform[] route;
        [SerializeField] private UnityEvent launch = new UnityEvent();
        private int next;
        public bool Cleared { get; private set; }
        public UnityEvent Launch => launch;
        public Transform Waypoint => route[Mathf.Min(next, route.Length - 1)];

        private void Update()
        {
            if (next < route.Length - 1 && Vector3.Distance(player.position, Waypoint.position) < 4.5f) next++;
        }

        public void AuthorizeLaunch()
        {
            Cleared = true;
            launch.Invoke();
        }
    }
}
