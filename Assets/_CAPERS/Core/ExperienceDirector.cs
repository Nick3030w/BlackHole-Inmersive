using Capers.Interaction;
using UnityEngine;

namespace Capers.Core
{
    public sealed class ExperienceDirector : MonoBehaviour
    {
        [SerializeField] private ChapterDefinition current;
        [SerializeField] private ChapterDefinition next;
        [SerializeField] private ChapterDefinition home;
        [SerializeField] private ChapterDefinition laboratory;
        [SerializeField] private ChapterDefinition[] chapters;
        [SerializeField] private SceneTransitionManager transition;
        [SerializeField] private JourneyPlayer player;

        public ChapterDefinition Current => current;
        public JourneyPlayer Player => player;
        public bool Paused { get; private set; }
        public bool Busy => transition.Busy;
        public bool HasLaboratory => laboratory != null;

        private void Start()
        {
            if (current.Index > 0) SessionProgress.Enter(current.Index);
        }

        public void SetPause(bool paused)
        {
            if (Busy) return;
            Paused = paused;
            if (player != null) player.SetPaused(paused);
        }

        public void Advance() => transition.Load(next);
        public void Repeat() => transition.Load(current);
        public void ReturnToMenu() => transition.Load(home);
        public void OpenLaboratory() => transition.Load(laboratory);
        public void NewSession()
        {
            SessionProgress.Reset();
            transition.Load(chapters[0]);
        }

        public void ContinueSession()
        {
            transition.Load(chapters[Mathf.Clamp(SessionProgress.Chapter - 1, 0, chapters.Length - 1)]);
        }
    }
}
