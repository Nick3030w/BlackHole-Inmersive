using Capers.Core;
using UnityEngine;

namespace Capers.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class BlackHoleInteriorRenderer : MonoBehaviour
    {
        [SerializeField] private BlackHoleExpeditionDirector expedition;
        [SerializeField] private Renderer exterior;
        [SerializeField] private Transform center;
        [SerializeField] private Material interiorTemplate;
        private Material interior;
        private Camera eye;

        public float Blend => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(12f, 6.8f, expedition.Radius));

        private void Awake()
        {
            eye = GetComponent<Camera>();
            if (interiorTemplate != null && interiorTemplate.shader.isSupported) interior = new Material(interiorTemplate);
        }

        private void LateUpdate()
        {
            bool drawExterior = interior == null || Blend < .999f;
            if (exterior.enabled != drawExterior) exterior.enabled = drawExterior;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            float blend = Blend;
            if (interior == null || blend <= .001f)
            {
                Graphics.Blit(source, destination);
                return;
            }

            float fov = Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad * .5f);
            interior.SetVector("_Projection", new Vector4(eye.aspect * fov, fov));
            interior.SetMatrix("_ViewToWorld", transform.localToWorldMatrix);
            Vector3 outward = (transform.position - center.position).normalized;
            interior.SetVector("_Outward", new Vector4(outward.x, outward.y, outward.z));
            interior.SetVector("_Model", new Vector4(Mathf.Max(.28f, expedition.Radius), blend,
                (float)expedition.ProperTime, 0));
            Graphics.Blit(source, destination, interior);
        }

        private void OnDestroy()
        {
            if (interior != null) Destroy(interior);
        }
    }
}
