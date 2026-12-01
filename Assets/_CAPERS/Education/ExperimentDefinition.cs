using UnityEngine;

namespace Capers.Education
{
    [CreateAssetMenu(menuName = "CAPERS/First Contact Experiment")]
    public sealed class ExperimentDefinition : ScriptableObject
    {
        [SerializeField] private float[] impactParameters = { 3.5f, 2.603f, 2.3f };
        public int Count => impactParameters.Length;
        public float Impact(int index) => impactParameters[index];
    }
}
