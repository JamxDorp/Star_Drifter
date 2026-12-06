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
        [SerializeField] private GameObject resetConfirmationPopup;

        [Header("UI Elements")]
        [SerializeField] private TMP_Text playButtonLabel;
        [SerializeField] private TMP_Text progressSummaryText;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private TMP_Dropdown displayModeDropdown;

        private void Start()
        {
            if (resetConfirmationPopup != null)
            {
                resetConfirmationPopup.SetActive(false);
            }

            GameManager gm = GameManager.EnsureInstance();
            gm.ConfigureVideoSettings(resolutionDropdown, displayModeDropdown);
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
            if (resetConfirmationPopup != null)
            {
                resetConfirmationPopup.SetActive(true);
            }
        }

        public void OnCancelResetProgressClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            if (resetConfirmationPopup != null)
            {
                resetConfirmationPopup.SetActive(false);
            }
        }

        public void OnConfirmResetProgressClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            if (resetConfirmationPopup != null)
            {
                resetConfirmationPopup.SetActive(false);
            }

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
