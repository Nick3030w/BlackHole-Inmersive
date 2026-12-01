using UnityEngine;
using UnityEngine.Events;

namespace Capers.Core
{
    public sealed class ExpeditionAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource ambient;
        [SerializeField] private ExperienceDirector mission;
        [SerializeField] private UnityEvent<bool> pauseChanged = new UnityEvent<bool>();
        [SerializeField] private UnityEvent<bool> languageChanged = new UnityEvent<bool>();
        private bool paused;
        public float VoiceVolume { get; set; } = .72f;
        public float MusicVolume { get; set; } = .24f;
        public float AmbientVolume { get; set; } = .20f;
        public bool English { get; private set; }
        public bool Captions { get; private set; } = true;
        [SerializeField] private UnityEvent<bool> captionsChanged = new UnityEvent<bool>();
        public UnityEvent<bool> LanguageChanged => languageChanged;
        public UnityEvent<bool> CaptionsChanged => captionsChanged;
        public UnityEvent<bool> PauseChanged => pauseChanged;

        public void SetEnglish(bool value)
        {
            English = value;
            languageChanged.Invoke(value);
        }

        public void SetCaptions(bool value)
        {
            Captions = value;
            captionsChanged.Invoke(value);
        }

        private void Update()
        {
            if (paused != mission.Paused)
            {
                paused = mission.Paused;
                pauseChanged.Invoke(paused);
            }
            voice.volume = VoiceVolume;
            float duck = voice.isPlaying && VoiceVolume > .01f ? .42f : 1;
            ambient.volume = Mathf.MoveTowards(ambient.volume, AmbientVolume * duck, Time.unscaledDeltaTime * .4f);
            music.volume = Mathf.MoveTowards(music.volume, MusicVolume * (duck < 1 ? .54f : 1), Time.unscaledDeltaTime * .4f);
        }
    }
}
