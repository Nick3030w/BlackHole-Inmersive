using UnityEngine;

namespace Capers.Core
{
    [CreateAssetMenu(menuName = "CAPERS/Journey Chapter")]
    public sealed class ChapterDefinition : ScriptableObject
    {
        [SerializeField] private string sceneName;
        [SerializeField] private string displayTitle;
        [SerializeField, Range(0, 3)] private int index;
        public string SceneName => sceneName;
        public string Title => displayTitle;
        public int Index => index;
    }
}
