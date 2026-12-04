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
        [SerializeField] private List<Button> levelButtons;

        [Header("Visual Style")]
        [SerializeField] private Sprite nodeCircleSprite;
        [SerializeField] private Sprite starIconSprite;
        [SerializeField] private Color unlockedNodeColor = new Color(1.0f, 0.89f, 0.30f, 1f);
        [SerializeField] private Color completedNodeColor = new Color(1.0f, 0.96f, 0.65f, 1f);
        [SerializeField] private Color lockedNodeColor = new Color(0.28f, 0.35f, 0.48f, 0.75f);
        [SerializeField] private Color litSkyLineColor = new Color(0.95f, 0.85f, 0.38f, 0.78f);
        [SerializeField] private Color dimSkyLineColor = new Color(0.32f, 0.42f, 0.62f, 0.35f);

        private readonly List<RectTransform> _spawnedNodes = new List<RectTransform>();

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

            for (int i = 0; i < levelButtons.Count; i++)
            {
                LevelData lvl = levels[i];
                if (lvl == null) continue;

                int levelNum = lvl.LevelNumber;
                bool unlocked = gm.IsLevelUnlocked(levelNum);
                int bestStars = gm.GetBestStars(levelNum);
            }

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

        // AudioManager.EnsureInstance().PlayUiClick();
        // GameManager.EnsureInstance().LoadLevel(targetLevel);
    }
}
