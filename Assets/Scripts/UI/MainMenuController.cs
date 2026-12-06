using StarDrifter.Audio;
using StarDrifter.Core;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarDrifter.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("UI Elements")]
        [SerializeField] private TMP_Text playButtonLabel;
        [SerializeField] private TMP_Text progressSummaryText;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private TMP_Dropdown displayModeDropdown;

        private readonly List<Resolution> _availableResolutions = new List<Resolution>();
        private static readonly FullScreenMode[] DisplayModes =
        {
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.Windowed,
            FullScreenMode.FullScreenWindow
        };

        private void Start()
        {
            GameManager gm = GameManager.EnsureInstance();
            InitializeVideoSettings();
            ShowMainPanel();
            RefreshSummary(gm);

            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(gm.SaveData.musicVolume);
                musicSlider.onValueChanged.AddListener(OnMusicChanged);
            }

            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(gm.SaveData.sfxVolume);
                sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            }
        }

        private void InitializeVideoSettings()
        {
            Resolution[] supportedResolutions = Screen.resolutions;
            for (int i = 0; i < supportedResolutions.Length; i++)
            {
                Resolution resolution = supportedResolutions[i];
                if (_availableResolutions.Count == 0
                    || _availableResolutions[_availableResolutions.Count - 1].width != resolution.width
                    || _availableResolutions[_availableResolutions.Count - 1].height != resolution.height)
                {
                    _availableResolutions.Add(resolution);
                }
            }

            if (_availableResolutions.Count == 0)
            {
                _availableResolutions.Add(Screen.currentResolution);
            }

            int savedWidth = PlayerPrefs.GetInt("VideoWidth", Screen.currentResolution.width);
            int savedHeight = PlayerPrefs.GetInt("VideoHeight", Screen.currentResolution.height);
            int resolutionIndex = FindResolutionIndex(savedWidth, savedHeight);
            int displayModeIndex = 0;
            if (PlayerPrefs.HasKey("DisplayMode"))
            {
                int savedMode = PlayerPrefs.GetInt("DisplayMode");
                for (int i = 0; i < DisplayModes.Length; i++)
                {
                    if ((int)DisplayModes[i] == savedMode) displayModeIndex = i;
                }
            }

            if (resolutionDropdown != null)
            {
                List<TMP_Dropdown.OptionData> options = new List<TMP_Dropdown.OptionData>();
                for (int i = 0; i < _availableResolutions.Count; i++)
                {
                    Resolution resolution = _availableResolutions[i];
                    options.Add(new TMP_Dropdown.OptionData($"{resolution.width} x {resolution.height}"));
                }
                resolutionDropdown.ClearOptions();
                resolutionDropdown.AddOptions(options);
                resolutionDropdown.SetValueWithoutNotify(resolutionIndex);
                resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
            }

            if (displayModeDropdown != null)
            {
                displayModeDropdown.ClearOptions();
                displayModeDropdown.AddOptions(new List<string> { "Fullscreen", "Windowed", "Fullscreen Windowed" });
                displayModeDropdown.SetValueWithoutNotify(displayModeIndex);
                displayModeDropdown.onValueChanged.AddListener(OnDisplayModeChanged);
            }

            Screen.fullScreenMode = DisplayModes[displayModeIndex];
            ApplyVideoSettings(resolutionIndex);
        }

        private int FindResolutionIndex(int width, int height)
        {
            for (int i = 0; i < _availableResolutions.Count; i++)
            {
                if (_availableResolutions[i].width == width && _availableResolutions[i].height == height)
                {
                    return i;
                }
            }

            for (int i = 0; i < _availableResolutions.Count; i++)
            {
                if (_availableResolutions[i].width == Screen.currentResolution.width
                    && _availableResolutions[i].height == Screen.currentResolution.height)
                {
                    return i;
                }
            }

            return 0;
        }

        private void ApplyVideoSettings(int resolutionIndex)
        {
            if (_availableResolutions.Count == 0) return;
            resolutionIndex = Mathf.Clamp(resolutionIndex, 0, _availableResolutions.Count - 1);
            Resolution resolution = _availableResolutions[resolutionIndex];
            Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreenMode);
            PlayerPrefs.SetInt("VideoWidth", resolution.width);
            PlayerPrefs.SetInt("VideoHeight", resolution.height);
            PlayerPrefs.SetInt("DisplayMode", (int)Screen.fullScreenMode);
            PlayerPrefs.Save();
        }

        private void OnResolutionChanged(int index)
        {
            ApplyVideoSettings(index);
        }

        private void OnDisplayModeChanged(int index)
        {
            if (index < 0 || index >= DisplayModes.Length) return;
            Screen.fullScreenMode = DisplayModes[index];
            int resolutionIndex = resolutionDropdown != null ? resolutionDropdown.value : 0;
            ApplyVideoSettings(resolutionIndex);
        }

        private void RefreshSummary(GameManager gm)
        {
            int totalStars = gm.SaveData.GetTotalStars();
            int maxStars = gm.GetTotalLevels() * 3;
            int highest = gm.SaveData.highestUnlockedLevel;

            if (playButtonLabel != null)
            {
                playButtonLabel.text = totalStars > 0 || highest > 1 ? "Continue" : "Play";
            }

            if (progressSummaryText != null)
            {
                progressSummaryText.text = $"Stars Lit: {totalStars} / {maxStars}";
            }
        }

        public void OnPlayClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().StartOrContinueGame();
        }

        public void OnLevelMapClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().LoadLevelMap();
        }

        public void OnOpenSettingsClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            if (mainPanel != null) mainPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void OnCloseSettingsClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            ShowMainPanel();
        }

        public void OnResetProgressClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager gm = GameManager.EnsureInstance();
            gm.ResetSaveProgress();
            RefreshSummary(gm);
        }

        public void OnQuitClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().QuitGame();
        }

        private void ShowMainPanel()
        {
            if (mainPanel != null) mainPanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void OnMusicChanged(float val)
        {
            GameManager gm = GameManager.EnsureInstance();
            gm.SetAudioVolumes(val, gm.SaveData.sfxVolume);
        }

        private void OnSfxChanged(float val)
        {
            GameManager gm = GameManager.EnsureInstance();
            gm.SetAudioVolumes(gm.SaveData.musicVolume, val);
        }
    }
}
