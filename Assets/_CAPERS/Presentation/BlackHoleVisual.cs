using UnityEngine;

namespace Capers.Presentation
{
    public sealed class BlackHoleVisual : MonoBehaviour
    {
        [SerializeField] private GameObject scingularity;
        [SerializeField] private GameObject prototype;
        [SerializeField] private ReflectionProbe probe;

        public bool UsesPrototype => prototype.activeSelf;

        private System.Collections.IEnumerator Start()
        {
            yield return null;
            probe.RenderProbe();
        }

        public void UsePrototype(bool value)
        {
            scingularity.SetActive(!value);
            prototype.SetActive(value);
        }
    }
}
