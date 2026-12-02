using System.Collections;
using StarDrifter.Audio;
using StarDrifter.Core;
using StarDrifter.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarDrifter.UI
{
    /// <summary>
    /// Controls all in-level UI: HUD counters, projected stars, action buttons,
    /// feedback toasts, pause menu (with audio sliders and visual rule guide),
    /// and the level-complete celebration overlay.
    /// </summary>
    public sealed class LevelHUDController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private LevelManager levelManager;

        [Header("HUD Elements")]
        [SerializeField] private TMP_Text levelHeaderText;
        [SerializeField] private TMP_Text movesText;
        [SerializeField] private TMP_Text linesLeftText;
        [SerializeField] private Image[] hudStarIcons;
        [SerializeField] private Button undoButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button pauseMenuButton;

        [Header("Toast & Story")]
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private CanvasGroup feedbackGroup;
        [SerializeField] private TMP_Text storyBannerText;
        [SerializeField] private CanvasGroup storyBannerGroup;

        [Header("Pause Overlay")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject pauseMainView;
        [SerializeField] private GameObject pauseSettingsView;
        [SerializeField] private GameObject pauseGuideView;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;

        [Header("Level Complete Overlay")]
        [SerializeField] private GameObject completePanel;
        [SerializeField] private TMP_Text completeTitleText;
        [SerializeField] private TMP_Text completeStatsText;
        [SerializeField] private Image completeConstellationImage;
        [SerializeField] private Image[] completeStarIcons;
        [SerializeField] private TMP_Text nextLevelButtonText;

        [Header("Star Colors")]
        [SerializeField] private Color earnedStarColor = new Color(1.0f, 0.89f, 0.25f, 1f);
        [SerializeField] private Color emptyStarColor = new Color(0.28f, 0.35f, 0.48f, 0.55f);

        private Coroutine _feedbackRoutine;
        private Coroutine _storyRoutine;

        private void Awake()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (completePanel != null) completePanel.SetActive(false);
            if (feedbackGroup != null) feedbackGroup.alpha = 0f;
            if (storyBannerGroup != null) storyBannerGroup.alpha = 0f;
        }

        private void Start()
        {
            GameManager gm = GameManager.EnsureInstance();
            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.SetValueWithoutNotify(gm.SaveData.musicVolume);
                musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            }
            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.SetValueWithoutNotify(gm.SaveData.sfxVolume);
                sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
            }
        }

        public void UpdateHud(
            int levelNumber,
            string levelTitle,
            int moves,
            int optimalMoves,
            int linesLeft,
            int totalBudget,
            int projectedStars,
            bool canUndo)
        {
            if (levelHeaderText != null)
            {
                levelHeaderText.text = $"Level {levelNumber}  —  {levelTitle}";
            }

            if (movesText != null)
            {
                movesText.text = $"Moves: {moves}  (Best: {optimalMoves})";
            }

            if (linesLeftText != null)
            {
                linesLeftText.text = $"Lines: {linesLeft}/{totalBudget}";
            }

            if (undoButton != null)
            {
                undoButton.interactable = canUndo;
            }

            ApplyStarTint(hudStarIcons, projectedStars);
        }

        public void ShowFeedback(string message)
        {
            if (string.IsNullOrEmpty(message) || feedbackText == null || feedbackGroup == null)
            {
                return;
            }

            feedbackText.text = message;
            if (_feedbackRoutine != null)
            {
                StopCoroutine(_feedbackRoutine);
            }
            _feedbackRoutine = StartCoroutine(FadeBannerRoutine(feedbackGroup, 0.1f, 1.4f, 0.45f));
        }

        public void ShowStoryBanner(string caption)
        {
            if (string.IsNullOrWhiteSpace(caption) || storyBannerText == null || storyBannerGroup == null)
            {
                return;
            }

            storyBannerText.text = caption;
            if (_storyRoutine != null)
            {
                StopCoroutine(_storyRoutine);
            }
            _storyRoutine = StartCoroutine(FadeBannerRoutine(storyBannerGroup, 0.35f, 3.2f, 0.8f));
        }

        public void SetPauseMenuVisible(bool visible)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(visible);
            }

            if (visible)
            {
                ShowPauseMainSection();
            }
        }

        public void ShowPauseMainSection()
        {
            if (pauseMainView != null) pauseMainView.SetActive(true);
            if (pauseSettingsView != null) pauseSettingsView.SetActive(false);
            if (pauseGuideView != null) pauseGuideView.SetActive(false);
        }

        public void ShowPauseSettingsSection()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            if (pauseMainView != null) pauseMainView.SetActive(false);
            if (pauseSettingsView != null) pauseSettingsView.SetActive(true);
            if (pauseGuideView != null) pauseGuideView.SetActive(false);
        }

        public void ShowPauseGuideSection()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            if (pauseMainView != null) pauseMainView.SetActive(false);
            if (pauseSettingsView != null) pauseSettingsView.SetActive(false);
            if (pauseGuideView != null) pauseGuideView.SetActive(true);
        }

        public void ShowLevelComplete(
            int levelNumber,
            string constellationName,
            int moves,
            int optimalMoves,
            int earnedStars,
            Sprite constellationFigure)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }

            if (completePanel != null)
            {
                completePanel.SetActive(true);
            }

            if (completeTitleText != null)
            {
                completeTitleText.text = string.IsNullOrEmpty(constellationName)
                    ? $"Level {levelNumber} Complete"
                    : $"{constellationName} Lit";
            }

            if (completeStatsText != null)
            {
                completeStatsText.text = $"Moves: {moves}   |   Optimal: {optimalMoves}";
            }

            if (completeConstellationImage != null)
            {
                completeConstellationImage.sprite = constellationFigure;
                completeConstellationImage.enabled = constellationFigure != null;
            }

            if (nextLevelButtonText != null)
            {
                int total = GameManager.EnsureInstance().GetTotalLevels();
                nextLevelButtonText.text = levelNumber >= total ? "View Final Sky" : "Next Constellation";
            }

            ApplyStarTint(completeStarIcons, earnedStars);
        }

        // UI Button Hooks
        public void OnUndoClicked()
        {
            levelManager?.Undo();
        }

        public void OnResetClicked()
        {
            levelManager?.ResetLevel();
        }

        public void OnPauseClicked()
        {
            levelManager?.TogglePause();
        }

        public void OnResumeClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            levelManager?.SetPaused(false);
        }

        public void OnRestartFromPauseClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            if (completePanel != null) completePanel.SetActive(false);
            levelManager?.SetPaused(false);
            levelManager?.ResetLevel();
        }

        public void OnNextLevelClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().LoadNextLevel();
        }

        public void OnLevelMapClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().LoadLevelMap();
        }

        public void OnMainMenuClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().LoadMainMenu();
        }

        public void OnQuitClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().QuitGame();
        }

        private void OnMusicVolumeChanged(float value)
        {
            GameManager gm = GameManager.EnsureInstance();
            gm.SetAudioVolumes(value, gm.SaveData.sfxVolume);
        }

        private void OnSfxVolumeChanged(float value)
        {
            GameManager gm = GameManager.EnsureInstance();
            gm.SetAudioVolumes(gm.SaveData.musicVolume, value);
        }

        private void ApplyStarTint(Image[] icons, int starsCount)
        {
            if (icons == null)
            {
                return;
            }

            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] != null)
                {
                    icons[i].color = i < starsCount ? earnedStarColor : emptyStarColor;
                }
            }
        }

        private static IEnumerator FadeBannerRoutine(CanvasGroup group, float fadeIn, float hold, float fadeOut)
        {
            float elapsed = 0f;
            while (elapsed < fadeIn)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, fadeIn));
                yield return null;
            }
            group.alpha = 1f;

            yield return new WaitForSecondsRealtime(hold);

            elapsed = 0f;
            while (elapsed < fadeOut)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(elapsed / Mathf.Max(0.01f, fadeOut));
                yield return null;
            }
            group.alpha = 0f;
        }
    }
}
