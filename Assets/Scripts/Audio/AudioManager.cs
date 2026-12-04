using UnityEngine;
using UnityEngine.Audio;

namespace StarDrifter.Audio
{
    public sealed class AudioManager : MonoBehaviour
    {
        private const string MusicVolumeParameter = "MusicVolume";
        private const string SfxVolumeParameter = "SfxVolume";

        public static AudioManager Instance { get; private set; }

        [Header("Mixer")]
        [SerializeField] private AudioMixer mixer;

        [Header("Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Optional Custom Audio Clips")]
        [SerializeField] private AudioClip ambientLoopClip;
        [SerializeField] private AudioClip validLinkClip;
        [SerializeField] private AudioClip removeLinkClip;
        [SerializeField] private AudioClip invalidLinkClip;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip CompletePuzzleMelodyClip;

        [Header("Optional Musical Scale Clips (Ascending)")]
        [SerializeField] private AudioClip[] scaleNoteClips;

        private float _musicVolume = 0.65f;
        private float _sfxVolume = 0.85f;
        private bool _initialized;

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

            Debug.LogError("AudioManager is missing from the scene. Add the AudioManager prefab.");
            return null;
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
            if (_initialized)
            {
                return;
            }

            _initialized = true;

            if (musicSource == null || sfxSource == null)
            {
                Debug.LogError("AudioManager is missing its Music or SFX AudioSource.", this);
                return;
            }

            if (ambientLoopClip != null)
            {
                musicSource.clip = ambientLoopClip;
            }

            ApplyVolumes(_musicVolume, _sfxVolume);

            if (musicSource.clip != null && !musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }

        public void ApplyVolumes(float musicVolume, float sfxVolume)
        {
            _musicVolume = Mathf.Clamp01(musicVolume);
            _sfxVolume = Mathf.Clamp01(sfxVolume);

            if (mixer != null)
            {
                mixer.SetFloat(MusicVolumeParameter, LinearToDecibels(_musicVolume));
                mixer.SetFloat(SfxVolumeParameter, LinearToDecibels(_sfxVolume));
                if (musicSource != null)
                {
                    musicSource.volume = 1f;
                }

                if (sfxSource != null)
                {
                    sfxSource.volume = 1f;
                }

                return;
            }

            if (musicSource != null)
            {
                musicSource.volume = _musicVolume;
            }

            if (sfxSource != null)
            {
                sfxSource.volume = _sfxVolume;
            }
        }

        public void PlayValidLink()
        {
            PlayOneShot(validLinkClip, 0.7f);
        }

        public void PlayRemoveLink()
        {
            PlayOneShot(removeLinkClip, 0.55f);
        }

        public void PlayInvalidLink()
        {
            PlayOneShot(invalidLinkClip, 0.6f);
        }

        public void PlayUiClick()
        {
            PlayOneShot(uiClickClip, 0.5f);
        }

        public void PlayScaleNote(int noteIndex, float volumeScale = 0.75f)
        {
            if (scaleNoteClips == null || scaleNoteClips.Length == 0)
            {
                return;
            }

            int clamped = Mathf.Clamp(noteIndex, 0, scaleNoteClips.Length - 1);
            PlayOneShot(scaleNoteClips[clamped], volumeScale);
        }

        public void PlayCompletionMelody()
        {
            PlayOneShot(CompletePuzzleMelodyClip, 0.8f);
        }

        private void PlayOneShot(AudioClip clip, float relativeVolume)
        {
            if (clip == null || sfxSource == null || _sfxVolume <= 0.001f)
            {
                return;
            }

            float scale = mixer != null ? relativeVolume : relativeVolume * _sfxVolume;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(scale));
        }

        private static float LinearToDecibels(float linear)
        {
            if (linear <= 0.0001f)
            {
                return -80f;
            }

            return Mathf.Log10(linear) * 20f;
        }
    }
}
