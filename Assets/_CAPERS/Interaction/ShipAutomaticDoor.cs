using UnityEngine;

namespace Capers.Interaction
{
    public sealed class ShipAutomaticDoor : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Transform[] leaves;
        [SerializeField] private Vector3[] worldOffsets;
        [SerializeField] private Collider barrier;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip clip;
        private Vector3[] closed;
        private float opening;
        private bool commandedOpen;
        public bool FullyOpen => opening >= 0.99f;

        private void Awake()
        {
            closed = new Vector3[leaves.Length];
            for (int i = 0; i < leaves.Length; i++) closed[i] = leaves[i].position;
        }

        private void Update()
        {
            Vector3 offset = player.position - transform.position;
            bool target = Mathf.Abs(offset.y) < 2f && offset.sqrMagnitude < (commandedOpen ? 36f : 20.25f);
            if (target != commandedOpen && audioSource != null && clip != null) audioSource.PlayOneShot(clip, 0.48f);
            commandedOpen = target;
            opening = Mathf.MoveTowards(opening, target ? 1f : 0f, Time.deltaTime * 1.65f);
            float eased = Mathf.SmoothStep(0, 1, opening);
            for (int i = 0; i < leaves.Length; i++) leaves[i].position = closed[i] + worldOffsets[i] * eased;
            if (barrier != null) barrier.enabled = opening < 0.78f;
        }
    }
}
