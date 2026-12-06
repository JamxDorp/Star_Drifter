using System.Collections.Generic;
using StarDrifter.Audio;
using StarDrifter.Core;
using StarDrifter.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarDrifter.UI
{
    public sealed class LevelMapController : MonoBehaviour
    {
        [Header("UI Controls")]
        [SerializeField] private TMP_Text totalStarsText;
        [SerializeField] private TMP_Text narrativeNoteText;
        [SerializeField] private Button finalCreditsButton;
        [SerializeField] private List<GameObject> levelButtons;

        [Header("Visual Style")]
        [SerializeField] private Sprite starIconSpriteLit;
        [SerializeField] private Sprite starIconSpriteDim;
        [SerializeField] private Color unlockedNodeColor = new Color(1.0f, 0.89f, 0.30f, 1f);
        [SerializeField] private Color lockedNodeColor = new Color(0.28f, 0.35f, 0.48f, 1f);
        [SerializeField] private Color litSkyLineColor = new Color(0.95f, 0.85f, 0.38f, 0.78f);
        [SerializeField] private Color dimSkyLineColor = new Color(0.32f, 0.42f, 0.62f, 0.35f);

        private void Start()
        {
            BuildLevelMap();
        }

        private void BuildLevelMap()
        {
            GameManager gm = GameManager.EnsureInstance();
            LevelCatalog catalog = gm.Catalog;
            if (catalog == null)
            {
                return;
            }

            IReadOnlyList<LevelData> levels = catalog.Levels;

            int buttonCount = levelButtons != null ? Mathf.Min(levelButtons.Count, levels.Count) : 0;
            if (levelButtons != null && levelButtons.Count != levels.Count)
            {
                Debug.LogWarning($"[LevelMapController] Found {levelButtons.Count} level buttons for {levels.Count} catalog levels.", this);
            }

            for (int i = 0; i < buttonCount; i++)
            {
                GameObject button = levelButtons[i];
                if (button == null) continue;

                LevelData lvl = levels[i];
                if (lvl == null) continue;

                int levelNum = lvl.LevelNumber;
                bool unlocked = gm.IsLevelUnlocked(levelNum);
                int bestStars = gm.GetBestStars(levelNum);

                button.GetComponent<Button>().interactable = unlocked;
                if (button.GetComponent<Image>() != null)
                {
                    button.GetComponent<Image>().color = unlocked ? unlockedNodeColor : lockedNodeColor;
                    button.GetComponent<Image>().sprite = unlocked ? starIconSpriteLit : starIconSpriteDim;
                }

                UpdateLevelStars(button.GetComponent<Button>(), bestStars);

                int targetLevel = levelNum;
                button.GetComponent<Button>().onClick.AddListener(() =>
                {
                    AudioManager.EnsureInstance().PlayUiClick();
                    GameManager.EnsureInstance().LoadLevel(targetLevel);
                });
            }

            UpdateRouteLineColors(gm, levels.Count);

            if (totalStarsText != null)
            {
                totalStarsText.text = $"Total Stars: {gm.SaveData.GetTotalStars()} / {levels.Count * 3}";
            }

            if (narrativeNoteText != null)
            {
                int highest = gm.SaveData.highestUnlockedLevel;
                if (gm.SaveData.gameCompleted)
                {
                    narrativeNoteText.text = "Every constellation shines as one connected sky.";
                }
                else if (highest >= 9)
                {
                    narrativeNoteText.text = "The constellations begin to glow, reaching for each other.";
                }
                else if (highest >= 5)
                {
                    narrativeNoteText.text = "The sky grows deeper. The figures sit close to one another.";
                }
                else
                {
                    narrativeNoteText.text = "The stars have fallen silent. Draw the lines to relight the sky.";
                }
            }

            if (finalCreditsButton != null)
            {
                finalCreditsButton.gameObject.SetActive(gm.SaveData.gameCompleted);
            }
        }

        public void OnBackToMenuClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().LoadMainMenu();
        }

        public void OnFinalCreditsClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().LoadFinalCredits();
        }

        private void UpdateLevelStars(Button button, int bestStars)
        {
            Image[] images = button.GetComponentsInChildren<Image>(true);
            int earnedStars = Mathf.Clamp(bestStars, 0, 3);

            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image == null || !image.gameObject.name.StartsWith("Star_")) continue;

                string suffix = image.gameObject.name.Substring("Star_".Length);
                if (!int.TryParse(suffix, out int starIndex)) continue;

                bool isEarned = starIndex < earnedStars;
                Sprite starSprite = isEarned ? starIconSpriteLit : starIconSpriteDim;
                if (starSprite != null)
                {
                    image.sprite = starSprite;
                }
            }
        }

        private void UpdateRouteLineColors(GameManager gameManager, int levelCount)
        {
            for (int levelNumber = 1; levelNumber < levelCount; levelNumber++)
            {
                GameObject routeLine = GameObject.Find($"RouteLine_{levelNumber}-{levelNumber + 1}");
                if (routeLine == null) continue;

                Image routeImage = routeLine.GetComponent<Image>();
                if (routeImage == null) continue;

                bool routeUnlocked = gameManager.IsLevelUnlocked(levelNumber)
                    && gameManager.IsLevelUnlocked(levelNumber + 1);
                routeImage.color = routeUnlocked ? litSkyLineColor : dimSkyLineColor;
            }
        }
    }
}
