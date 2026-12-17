using System.Collections.Generic;
using System.Threading.Tasks;
using CodeSprout.Core.Sound;
using UnityEngine;

namespace CodeSprout.Game.Audio
{
    /// <summary>
    /// Plays the synthesized sound effects. Clips are rendered once at start-up from
    /// <see cref="Synth"/>; a small pool of AudioSources lets sounds overlap. The on/off choice
    /// is kept in PlayerPrefs. The background music is rendered on a worker thread (it takes a
    /// moment) and fades in once ready; it has its own on/off switch.
    /// </summary>
    public static class Sounds
    {
        private const string PrefKey = "codesprout.sound";
        private const string MusicPrefKey = "codesprout.music";
        private const float MusicVolume = 0.32f;
        private const int Voices = 6;

        private static readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        private static readonly List<AudioSource> sources = new List<AudioSource>();
        private static int next;
        private static AudioSource music;
        private static Task<float[]> musicRender;
        private static float musicFade;

        public static bool Enabled { get; private set; } = true;

        public static bool MusicEnabled { get; private set; } = true;

        /// <summary>Raised when sound is switched on or off.</summary>
        public static event System.Action EnabledChanged;

        public static void Init(GameObject host)
        {
            Enabled = PlayerPrefs.GetInt(PrefKey, 1) == 1;
            MusicEnabled = PlayerPrefs.GetInt(MusicPrefKey, 1) == 1;
            music = host.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0;
            music.volume = 0;
            musicRender = Task.Run(() => Core.Sound.Music.Render());
            foreach (var sfx in Synth.All)
            {
                var samples = Synth.Render(sfx);
                var clip = AudioClip.Create("sfx-" + sfx, samples.Length, 1, Synth.SampleRate, false);
                clip.SetData(samples, 0);
                clips[sfx] = clip;
            }
            for (int i = 0; i < Voices; i++)
            {
                var source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                sources.Add(source);
            }
        }

        public static void SetEnabled(bool value)
        {
            if (Enabled == value) return;
            Enabled = value;
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
            if (!value) foreach (var s in sources) s.Stop();
            EnabledChanged?.Invoke();
        }

        public static void Toggle() => SetEnabled(!Enabled);

        public static void SetMusicEnabled(bool value)
        {
            if (MusicEnabled == value) return;
            MusicEnabled = value;
            PlayerPrefs.SetInt(MusicPrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
            EnabledChanged?.Invoke();
        }

        public static void ToggleMusic() => SetMusicEnabled(!MusicEnabled);

        /// <summary>Call every frame: starts the music once rendered and fades it in and out.</summary>
        public static void Update(float dt)
        {
            if (music == null) return;
            if (music.clip == null && musicRender != null && musicRender.IsCompleted)
            {
                if (musicRender.Status == TaskStatus.RanToCompletion)
                {
                    var samples = musicRender.Result;
                    var clip = AudioClip.Create("music-garden", samples.Length, 1, Core.Sound.Synth.SampleRate, false);
                    clip.SetData(samples, 0);
                    music.clip = clip;
                }
                else Debug.LogWarning("CodeSprout music failed to render: " + musicRender.Exception);
                musicRender = null;
            }
            if (music.clip == null) return;
            float target = MusicEnabled ? 1f : 0f;
            musicFade = Mathf.MoveTowards(musicFade, target, dt / (target > musicFade ? 2.5f : 0.4f));
            music.volume = musicFade * MusicVolume;
            if (musicFade > 0 && !music.isPlaying) music.Play();
            else if (musicFade <= 0 && music.isPlaying) music.Pause();
        }

        /// <param name="pitch">1 = as rendered; small changes keep repeated sounds lively.</param>
        public static void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            if (!Enabled || sources.Count == 0 || !clips.TryGetValue(sfx, out var clip)) return;
            var source = sources[next];
            next = (next + 1) % sources.Count;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        /// <summary>Like <see cref="Play"/> with a slight random pitch, for sounds that repeat a lot.</summary>
        public static void PlayVaried(Sfx sfx, float volume = 1f, float spread = 0.06f) =>
            Play(sfx, volume, 1f + Random.Range(-spread, spread));
    }
}
