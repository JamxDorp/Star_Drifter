using System;
using StarDrifter.Audio;
using StarDrifter.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace StarDrifter.Core
{
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private LevelCatalog levelCatalog;

        private SaveData _saveData;
        private int _currentLevelNumber = 1;

        public LevelCatalog Catalog => levelCatalog;
        public SaveData SaveData => _saveData;
        public int CurrentLevelNumber => _currentLevelNumber;

        public event Action OnSaveDataChanged;

        public static GameManager EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }

            GameManager existing = FindFirstObjectByType<GameManager>();
            if (existing != null)
            {
                existing.Initialize();
                return existing;
            }

            GameObject go = new GameObject("GameManager");
            GameManager created = go.AddComponent<GameManager>();
            created.Initialize();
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
            Initialize();
            StartCoroutine(InitializeAudio());
        }

        private void Initialize()
        {
            if (levelCatalog == null)
            {
                levelCatalog = Resources.Load<LevelCatalog>("LevelCatalog");
            }

            if (_saveData == null)
            {
                _saveData = SaveSystem.Load();
            }
        }

        public LevelData GetCurrentLevelData()
        {
            if (levelCatalog == null)
            {
                return null;
            }

            return levelCatalog.GetLevel(_currentLevelNumber);
        }

        public int GetTotalLevels()
        {
            return levelCatalog != null && levelCatalog.LevelCount > 0
                ? levelCatalog.LevelCount
                : SaveData.TotalLevelCount;
        }

        public bool IsLevelUnlocked(int levelNumber)
        {
            if (_saveData == null)
            {
                return levelNumber == 1;
            }

            return levelNumber >= 1 && levelNumber <= _saveData.highestUnlockedLevel;
        }

        public int GetBestStars(int levelNumber)
        {
            if (_saveData == null) return 0;
            int idx = levelNumber - 1;
            if (idx < 0 || idx >= _saveData.bestStars.Length) return 0;
            return _saveData.bestStars[idx];
        }

        public int CompleteCurrentLevel(int movesUsed)
        {
            LevelData level = GetCurrentLevelData();
            int stars = level != null ? level.CalculateStarRating(movesUsed) : 1;
            SaveSystem.RecordLevelCompletion(_saveData, _currentLevelNumber, stars, movesUsed, GetTotalLevels());
            OnSaveDataChanged?.Invoke();
            return stars;
        }

        public void SetAudioVolumes(float musicVolume, float sfxVolume)
        {
            _saveData.musicVolume = Mathf.Clamp01(musicVolume);
            _saveData.sfxVolume = Mathf.Clamp01(sfxVolume);
            SaveSystem.Save(_saveData);
            AudioManager.EnsureInstance().ApplyVolumes(_saveData.musicVolume, _saveData.sfxVolume);
        }

        public void ResetSaveProgress()
        {
            float music = _saveData != null ? _saveData.musicVolume : 0.65f;
            float sfx = _saveData != null ? _saveData.sfxVolume : 0.85f;
            _saveData = new SaveData { musicVolume = music, sfxVolume = sfx };
            _saveData.EnsureValidShape();
            SaveSystem.Save(_saveData);
            OnSaveDataChanged?.Invoke();
        }

        public void StartOrContinueGame()
        {
            int targetLevel = _saveData != null ? Mathf.Clamp(_saveData.highestUnlockedLevel, 1, GetTotalLevels()) : 1;
            LoadLevel(targetLevel);
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameSceneNames.MainMenu);
        }

        public void LoadLevelMap()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameSceneNames.LevelMap);
        }

        public void LoadLevel(int levelNumber)
        {
            Time.timeScale = 1f;
            _currentLevelNumber = Mathf.Clamp(levelNumber, 1, GetTotalLevels());
            SceneManager.LoadScene(GameSceneNames.Level);
        }

        public void LoadNextLevel()
        {
            if (_currentLevelNumber >= GetTotalLevels())
            {
                LoadFinalCredits();
                return;
            }

            LoadLevel(_currentLevelNumber + 1);
        }

        public void LoadFinalCredits()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameSceneNames.Final);
        }

        public void QuitGame()
        {
            #if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
            #else
                        Application.Quit();
            #endif
        }

        private IEnumerator InitializeAudio()
        {
            yield return null;

            AudioManager audioManager = AudioManager.EnsureInstance();

            if (audioManager != null && _saveData != null)
            {
                audioManager.ApplyVolumes(
                    _saveData.musicVolume,
                    _saveData.sfxVolume
                );
            }
        }
    }
}
