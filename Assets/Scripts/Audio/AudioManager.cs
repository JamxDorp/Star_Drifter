using System.Collections;
using UnityEngine;

namespace StarDrifter.Audio
{
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Optional Custom Audio Clips")]
        [SerializeField] private AudioClip ambientLoopClip;
        [SerializeField] private AudioClip validLinkClip;
        [SerializeField] private AudioClip removeLinkClip;
        [SerializeField] private AudioClip invalidLinkClip;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip CompletePuzzleMelodyClip;

        [Header("Optional Musical Scale Clips (Ascending)")]
        [SerializeField] private AudioClip[] scaleNoteClips;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;

        private float _musicVolume = 0.65f;
        private float _sfxVolume = 0.85f;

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

            _musicSource.clip = ambientLoopClip != null ? ambientLoopClip : null;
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
            PlayOneShot(validLinkClip != null ? validLinkClip : null, 0.7f);
        }

        public void PlayRemoveLink()
        {
            PlayOneShot(removeLinkClip != null ? removeLinkClip : null, 0.55f);
        }

        public void PlayInvalidLink()
        {
            PlayOneShot(invalidLinkClip != null ? invalidLinkClip : null, 0.6f);
        }

        public void PlayUiClick()
        {
            PlayOneShot(uiClickClip != null ? uiClickClip : null, 0.5f);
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
                }
            }
        }

        public void PlayCompletionMelody()
        {
            if (CompletePuzzleMelodyClip != null)
            {
                PlayOneShot(CompletePuzzleMelodyClip, 0.8f);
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
    }
}
