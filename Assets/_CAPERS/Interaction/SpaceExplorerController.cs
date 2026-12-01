using UnityEngine;

namespace Capers.Interaction
{
    public sealed class SpaceExplorerController : MonoBehaviour
    {
        [SerializeField] private Transform center;
        [SerializeField, Min(.01f)] private float sensitivity = .115f;
        [SerializeField, Min(.1f)] private float nearSpeed = 2.1f;
        [SerializeField, Min(.1f)] private float farSpeed = 8.5f;
        [SerializeField, Min(.1f)] private float acceleration = 13f;
        [SerializeField] private float innerRadius = 7.2f;
        [SerializeField] private float outerRadius = 70;
        private Vector3 velocity;
        internal bool NavigationEnabled { get; set; }

        public float Sensitivity { get => sensitivity; set => sensitivity = value; }
        public Vector3 Position => transform.position;
        public float Radius => Vector3.Distance(center.position, transform.position);
        public float MinimumRadius => innerRadius;

        public void Look(Vector2 delta)
        {
            if (delta == Vector2.zero) return;
            transform.rotation = Quaternion.AngleAxis(delta.x * sensitivity, Vector3.up) * transform.rotation;
            transform.rotation *= Quaternion.AngleAxis(-delta.y * sensitivity, Vector3.right);
        }

        public void Move(Vector3 direction, bool boost, bool precise, bool brake, float dt)
        {
            if (!NavigationEnabled) return;
            Vector3 offset = transform.position - center.position;
            Vector3 radial = offset.sqrMagnitude > .0001f ? offset.normalized : Vector3.back;
            float speed = Mathf.Lerp(nearSpeed, farSpeed, Mathf.InverseLerp(innerRadius, 32, offset.magnitude));
            if (precise) speed *= .28f;
            else if (boost) speed *= 2.6f;
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (forward.sqrMagnitude < .001f) forward = Vector3.Cross(transform.right, Vector3.up);
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 input = right * direction.x + Vector3.up * direction.y + forward * direction.z;
            Vector3 target = brake ? Vector3.zero : Vector3.ClampMagnitude(input, 1) * speed;
            velocity = Vector3.MoveTowards(velocity, target, acceleration * (brake ? 3 : 1) * dt);
            Vector3 next = offset + velocity * dt;
            float radius = next.magnitude;
            if (radius < innerRadius || radius > outerRadius)
            {
                radial = radius > .001f ? next / radius : radial;
                next = radial * Mathf.Clamp(radius, innerRadius, outerRadius);
                float radialSpeed = Vector3.Dot(velocity, radial);
                if (radius < innerRadius ? radialSpeed < 0 : radialSpeed > 0) velocity -= radial * radialSpeed;
            }
            transform.position = center.position + next;
        }

        public void Stop() => velocity = Vector3.zero;
        public void Place(Vector3 direction, float radius) => transform.position = center.position + direction * radius;
    }
}
