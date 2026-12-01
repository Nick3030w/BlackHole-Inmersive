using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Capers.Core
{
    public sealed class SceneTransitionManager : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float duration = 0.65f;
        public float Opacity { get; private set; } = 1f;
        public bool Busy { get; private set; }

        private IEnumerator Start()
        {
            while (!Busy && Opacity > 0f)
            {
                Opacity = Mathf.MoveTowards(Opacity, 0f, Time.unscaledDeltaTime / duration);
                yield return null;
            }
        }

        public void Load(ChapterDefinition next)
        {
            if (!Busy && next != null) StartCoroutine(ChangeChapter(next.SceneName));
        }

        private IEnumerator ChangeChapter(string scene)
        {
            Busy = true;
            while (Opacity < 1f)
            {
                Opacity = Mathf.MoveTowards(Opacity, 1f, Time.unscaledDeltaTime / duration);
                yield return null;
            }
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        }

        private void OnGUI()
        {
            if (Opacity <= 0 || Event.current.type != EventType.Repaint) return;
            int depth = GUI.depth;
            GUI.depth = -1000;
            Color before = GUI.color;
            GUI.color = new Color(0, 0, 0, Opacity);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = before;
            GUI.depth = depth;
        }
    }
}
