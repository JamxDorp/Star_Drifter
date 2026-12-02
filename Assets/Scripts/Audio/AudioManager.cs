using System.Collections;
using UnityEngine;

namespace StarDrifter.Audio
{
    /// <summary>
    /// Persistent audio service handling the calm ambient loop, glassy musical-scale star chimes,
    /// link draw/remove feedback, and muted invalid-action sounds.
    /// Uses optional Inspector AudioClips and synthesizes clean procedural fallbacks when unassigned.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Optional Custom Audio Clips")]
        [SerializeField] private AudioClip ambientLoopClip;
        [SerializeField] private AudioClip validLinkClip;
        [SerializeField] private AudioClip removeLinkClip;
        [SerializeField] private AudioClip invalidLinkClip;
        [SerializeField] private AudioClip uiClickClip;

        [Header("Optional Musical Scale Clips (Ascending)")]
        [SerializeField] private AudioClip[] scaleNoteClips;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;

        private AudioClip _generatedAmbient;
        private AudioClip _generatedValidLink;
        private AudioClip _generatedRemoveLink;
        private AudioClip _generatedInvalidLink;
        private AudioClip _generatedUiClick;
        private AudioClip[] _generatedScaleNotes;

        private float _musicVolume = 0.65f;
        private float _sfxVolume = 0.85f;

        // C Major Pentatonic frequencies across 2 octaves for calm, harmonious melodies.
        private static readonly float[] ScaleFrequencies =
        {
            523.25f, // C5
            587.33f, // D5
            659.25f, // E5
            783.99f, // G5
            880.00f, // A5
            1046.50f, // C6
            1174.66f, // D6
            1318.51f, // E6
            1567.98f, // G6
            1760.00f  // A6
        };

        public float MusicVolume => _musicVolume;
        public float SfxVolume => _sfxVolume;

        public static AudioManager EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }

            AudioManager existing = FindFirstObjectByType<AudioManager>();
            if (existing != null)
            {
                existing.InitializeIfNeeded();
                return existing;
            }

            GameObject go = new GameObject("AudioManager");
            AudioManager created = go.AddComponent<AudioManager>();
            created.InitializeIfNeeded();
            return created;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeIfNeeded();
        }

        private void InitializeIfNeeded()
        {
            if (_musicSource != null)
            {
                return;
            }

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;

            GenerateFallbackClipsIfNeeded();

            _musicSource.clip = ambientLoopClip != null ? ambientLoopClip : _generatedAmbient;
            _musicSource.volume = _musicVolume;
            if (_musicSource.clip != null && !_musicSource.isPlaying)
            {
                _musicSource.Play();
            }
        }

        public void ApplyVolumes(float musicVolume, float sfxVolume)
        {
            InitializeIfNeeded();
            _musicVolume = Mathf.Clamp01(musicVolume);
            _sfxVolume = Mathf.Clamp01(sfxVolume);

            if (_musicSource != null)
            {
                _musicSource.volume = _musicVolume;
            }
            if (_sfxSource != null)
            {
                _sfxSource.volume = _sfxVolume;
            }
        }

        public void PlayValidLink()
        {
            PlayOneShot(validLinkClip != null ? validLinkClip : _generatedValidLink, 0.7f);
        }

        public void PlayRemoveLink()
        {
            PlayOneShot(removeLinkClip != null ? removeLinkClip : _generatedRemoveLink, 0.55f);
        }

        public void PlayInvalidLink()
        {
            PlayOneShot(invalidLinkClip != null ? invalidLinkClip : _generatedInvalidLink, 0.6f);
        }

        public void PlayUiClick()
        {
            PlayOneShot(uiClickClip != null ? uiClickClip : _generatedUiClick, 0.5f);
        }

        public void PlayScaleNote(int noteIndex, float volumeScale = 0.75f)
        {
            InitializeIfNeeded();
            if (scaleNoteClips != null && scaleNoteClips.Length > 0)
            {
                int clamped = Mathf.Clamp(noteIndex, 0, scaleNoteClips.Length - 1);
                if (scaleNoteClips[clamped] != null)
                {
                    PlayOneShot(scaleNoteClips[clamped], volumeScale);
                    return;
                }
            }

            if (_generatedScaleNotes != null && _generatedScaleNotes.Length > 0)
            {
                int idx = Mathf.Clamp(noteIndex, 0, _generatedScaleNotes.Length - 1);
                PlayOneShot(_generatedScaleNotes[idx], volumeScale);
            }
        }

        public void PlayCompletionMelody()
        {
            StartCoroutine(PlayCompletionArpeggioRoutine());
        }

        private IEnumerator PlayCompletionArpeggioRoutine()
        {
            int[] arpeggio = { 0, 2, 4, 5, 7 };
            for (int i = 0; i < arpeggio.Length; i++)
            {
                PlayScaleNote(arpeggio[i], 0.7f);
                yield return new WaitForSecondsRealtime(0.11f);
            }
        }

        private void PlayOneShot(AudioClip clip, float relativeVolume)
        {
            if (clip == null || _sfxSource == null || _sfxVolume <= 0.001f)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(relativeVolume * _sfxVolume));
        }

        private void GenerateFallbackClipsIfNeeded()
        {
            if (_generatedScaleNotes == null)
            {
                _generatedScaleNotes = new AudioClip[ScaleFrequencies.Length];
                for (int i = 0; i < ScaleFrequencies.Length; i++)
                {
                    _generatedScaleNotes[i] = CreateGlassyChimeClip($"ScaleNote_{i}", ScaleFrequencies[i], 0.55f);
                }
            }

            _generatedValidLink ??= CreateGlassyChimeClip("ValidLink", 783.99f, 0.28f);
            _generatedRemoveLink ??= CreateGlassyChimeClip("RemoveLink", 392.00f, 0.22f);
            _generatedUiClick ??= CreateGlassyChimeClip("UiClick", 659.25f, 0.14f);
            _generatedInvalidLink ??= CreateMutedRejectClip("InvalidLink");
            _generatedAmbient ??= CreateAmbientPadClip("AmbientSkyLoop");
        }

        private static AudioClip CreateGlassyChimeClip(string name, float frequency, float duration)
        {
            const int sampleRate = 24000;
            int samples = Mathf.Max(256, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float attack = Mathf.Clamp01(t / 0.008f);
                float decay = Mathf.Exp(-t * (6.2f / Mathf.Max(0.15f, duration)));
                float fundamental = Mathf.Sin(2f * Mathf.PI * frequency * t);
                float harmonic = 0.25f * Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * Mathf.Exp(-t * 14f);
                data[i] = (fundamental + harmonic) * attack * decay * 0.22f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateMutedRejectClip(string name)
        {
            const int sampleRate = 24000;
            const float duration = 0.18f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 18f);
                float freq = Mathf.Lerp(185f, 115f, t / duration);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.20f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientPadClip(string name)
        {
            const int sampleRate = 24000;
            const float duration = 8.0f; // Exact integer-cycle friendly pad loop
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            // Soft C-major-9 celestial drone frequencies tuned to complete integer cycles over 8s.
            float[] padFreqs = { 130.75f, 196.00f, 246.875f, 293.625f };
            float[] padAmps = { 0.055f, 0.035f, 0.025f, 0.020f };

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float breathe = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * (1f / duration) * t);
                float sample = 0f;
                for (int f = 0; f < padFreqs.Length; f++)
                {
                    sample += Mathf.Sin(2f * Mathf.PI * padFreqs[f] * t) * padAmps[f];
                }
                data[i] = sample * breathe;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
