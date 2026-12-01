using UnityEngine;

namespace Capers.Presentation
{
    public sealed class StationLighting : MonoBehaviour
    {
        [SerializeField] private Transform observer;
        [SerializeField] private Transform[] vendorRoots;
        [SerializeField] private float radius = 18f;
        private Light[] lights;
        private float remaining;

        private void Awake()
        {
            var active = new System.Collections.Generic.List<Light>();
            foreach (Transform root in vendorRoots)
            foreach (Light source in root.GetComponentsInChildren<Light>())
            {
                if (!source.enabled || source.type == LightType.Directional || source.bakingOutput.lightmapBakeType == LightmapBakeType.Baked)
                    continue;
                source.shadows = LightShadows.None;
                source.renderMode = LightRenderMode.ForceVertex;
                active.Add(source);
            }
            lights = active.ToArray();
        }

        private void Update()
        {
            remaining -= Time.unscaledDeltaTime;
            if (remaining > 0) return;
            remaining = 0.3f;
            float squared = radius * radius;
            foreach (Light source in lights)
                source.enabled = (source.transform.position - observer.position).sqrMagnitude < squared;
        }
    }
}
