using System.Collections.Generic;
using StarDrifter.Audio;
using StarDrifter.Core;
using StarDrifter.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarDrifter.UI
{
    /// <summary>
    /// Displays the 10-level sky constellation map, where nodes form one connected sky picture.
    /// Shows unlock state, 1-3 star ratings, constellation glow on late chapters, and navigation.
    /// </summary>
    public sealed class LevelMapController : MonoBehaviour
    {
        [Header("Containers")]
        [SerializeField] private RectTransform mapCanvasArea;
        [SerializeField] private RectTransform linesLayer;
        [SerializeField] private RectTransform nodesLayer;

        [Header("UI Controls")]
        [SerializeField] private TMP_Text totalStarsText;
        [SerializeField] private TMP_Text narrativeNoteText;
        [SerializeField] private Button finalCreditsButton;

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
            if (catalog == null || mapCanvasArea == null || nodesLayer == null)
            {
                return;
            }

            IReadOnlyList<LevelData> levels = catalog.Levels;
            _spawnedNodes.Clear();

            Vector2 areaSize = mapCanvasArea.rect.size;
            if (areaSize.x < 100f || areaSize.y < 100f)
            {
                areaSize = new Vector2(1500f, 760f);
            }

            for (int i = 0; i < levels.Count; i++)
            {
                LevelData lvl = levels[i];
                if (lvl == null) continue;

                int levelNum = lvl.LevelNumber;
                bool unlocked = gm.IsLevelUnlocked(levelNum);
                int bestStars = gm.GetBestStars(levelNum);

                Vector2 anchoredPos = new Vector2(
                    (lvl.MapNormalizedPosition.x - 0.5f) * (areaSize.x * 0.82f),
                    (lvl.MapNormalizedPosition.y - 0.5f) * (areaSize.y * 0.76f));

                RectTransform nodeRect = CreateMapNode(lvl, anchoredPos, unlocked, bestStars);
                _spawnedNodes.Add(nodeRect);
            }

            // Connect the 10 nodes to form a grand connected sky constellation.
            if (linesLayer != null)
            {
                for (int i = 0; i < _spawnedNodes.Count - 1; i++)
                {
                    bool bothCompleted = gm.GetBestStars(i + 1) > 0 && gm.IsLevelUnlocked(i + 2);
                    CreateConnectorLine(
                        _spawnedNodes[i].anchoredPosition,
                        _spawnedNodes[i + 1].anchoredPosition,
                        bothCompleted ? litSkyLineColor : dimSkyLineColor);
                }

                // Close the outer celestial ring once Levels 9-10 are reached (GDD 4.2).
                if (_spawnedNodes.Count >= 10)
                {
                    bool ringLit = gm.SaveData.gameCompleted;
                    CreateConnectorLine(
                        _spawnedNodes[9].anchoredPosition,
                        _spawnedNodes[0].anchoredPosition,
                        ringLit ? litSkyLineColor : dimSkyLineColor);
                }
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

        private RectTransform CreateMapNode(LevelData lvl, Vector2 pos, bool unlocked, int bestStars)
        {
            GameObject nodeGo = new GameObject($"MapNode_{lvl.LevelNumber:00}", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = nodeGo.GetComponent<RectTransform>();
            rect.SetParent(nodesLayer, false);
            rect.sizeDelta = new Vector2(86f, 86f);
            rect.anchoredPosition = pos;

            Image bg = nodeGo.GetComponent<Image>();
            bg.sprite = nodeCircleSprite;
            bg.color = bestStars > 0 ? completedNodeColor : (unlocked ? unlockedNodeColor : lockedNodeColor);

            Button btn = nodeGo.GetComponent<Button>();
            btn.interactable = unlocked;
            int targetLevel = lvl.LevelNumber;
            btn.onClick.AddListener(() =>
            {
                AudioManager.EnsureInstance().PlayUiClick();
                GameManager.EnsureInstance().LoadLevel(targetLevel);
            });

            // Number label inside node
            GameObject labelGo = new GameObject("Number", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = labelGo.GetComponent<TextMeshProUGUI>();
            tmp.text = lvl.LevelNumber.ToString();
            tmp.fontSize = 30;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = unlocked ? new Color(0.05f, 0.08f, 0.14f, 1f) : new Color(0.75f, 0.82f, 0.92f, 0.65f);

            // Title & stars below node
            GameObject titleGo = new GameObject("Caption", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform titleRect = titleGo.GetComponent<RectTransform>();
            titleRect.SetParent(rect, false);
            titleRect.sizeDelta = new Vector2(180f, 34f);
            titleRect.anchoredPosition = new Vector2(0f, -58f);

            TextMeshProUGUI titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            titleTmp.text = unlocked ? lvl.LevelTitle : $"{lvl.LevelTitle}\n<size=13>Locked</size>";
            titleTmp.fontSize = 15;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = unlocked ? new Color(0.93f, 0.95f, 1f, 0.95f) : new Color(0.55f, 0.62f, 0.75f, 0.75f);

            if (unlocked && starIconSprite != null)
            {
                for (int s = 0; s < 3; s++)
                {
                    GameObject starGo = new GameObject($"Star_{s}", typeof(RectTransform), typeof(Image));
                    RectTransform starRect = starGo.GetComponent<RectTransform>();
                    starRect.SetParent(rect, false);
                    starRect.sizeDelta = new Vector2(18f, 18f);
                    starRect.anchoredPosition = new Vector2((s - 1) * 22f, -76f);

                    Image starImg = starGo.GetComponent<Image>();
                    starImg.sprite = starIconSprite;
                    starImg.preserveAspect = true;
                    starImg.raycastTarget = false;
                    starImg.color = s < bestStars
                        ? new Color(1.0f, 0.89f, 0.25f, 1f)
                        : new Color(0.32f, 0.40f, 0.55f, 0.5f);
                }
            }

            return rect;
        }

        private void CreateConnectorLine(Vector2 a, Vector2 b, Color color)
        {
            GameObject lineGo = new GameObject("SkyConnector", typeof(RectTransform), typeof(Image));
            RectTransform rect = lineGo.GetComponent<RectTransform>();
            rect.SetParent(linesLayer, false);

            Vector2 dir = b - a;
            float dist = dir.magnitude;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            rect.sizeDelta = new Vector2(dist, 4f);
            rect.anchoredPosition = (a + b) * 0.5f;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);

            Image img = lineGo.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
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
    }
}
