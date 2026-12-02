using StarDrifter.Core;
using StarDrifter.Data;
using StarDrifter.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarDrifter.UI
{
    /// <summary>
    /// Floating hover card displaying a star's icon, accessible title, one-sentence rule,
    /// and current incoming link slots without relying on logic-gate jargon.
    /// </summary>
    public sealed class HoverRuleCardUI : MonoBehaviour
    {
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private Canvas parentCanvas;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text ruleText;
        [SerializeField] private TMP_Text inputCountText;
        [SerializeField] private Vector2 cursorOffset = new Vector2(24f, -24f);

        private void Awake()
        {
            if (cardRect == null)
            {
                cardRect = GetComponent<RectTransform>();
            }

            if (parentCanvas == null)
            {
                parentCanvas = GetComponentInParent<Canvas>();
            }

            Hide();
        }

        public void ShowForStar(StarNode star, Vector2 screenPosition)
        {
            if (star == null)
            {
                Hide();
                return;
            }

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            StarVisualEntry visual = star.VisualEntry;
            if (iconImage != null)
            {
                iconImage.sprite = star.IsLit && visual.onSprite != null ? visual.onSprite : visual.offSprite;
                iconImage.enabled = iconImage.sprite != null;
            }

            if (titleText != null)
            {
                titleText.text = string.IsNullOrEmpty(visual.displayName)
                    ? star.Type.ToString()
                    : visual.displayName;
            }

            if (ruleText != null)
            {
                ruleText.text = visual.shortRule;
            }

            if (inputCountText != null)
            {
                if (star.Type == StarType.Source)
                {
                    inputCountText.text = star.StartLit ? "Shining" : "Dark";
                }
                else if (star.Type == StarType.Pulsar && star.IsPulsarLatched)
                {
                    inputCountText.text = $"Inputs: {star.ConnectedInputs}/{star.MaxInputs} (Lit)";
                }
                else
                {
                    inputCountText.text = $"Inputs: {star.ConnectedInputs}/{star.MaxInputs}";
                }
            }

            PositionNearScreenPoint(screenPosition);
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void PositionNearScreenPoint(Vector2 screenPosition)
        {
            if (cardRect == null || parentCanvas == null)
            {
                return;
            }

            RectTransform canvasRect = parentCanvas.transform as RectTransform;
            if (canvasRect == null)
            {
                return;
            }

            Vector2 localPoint;
            Camera uiCam = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, uiCam, out localPoint);

            Vector2 targetPos = localPoint + cursorOffset;
            Vector2 halfCanvas = canvasRect.rect.size * 0.5f;
            Vector2 cardSize = cardRect.rect.size;

            float minX = -halfCanvas.x + 16f;
            float maxX = halfCanvas.x - cardSize.x - 16f;
            float minY = -halfCanvas.y + cardSize.y + 16f;
            float maxY = halfCanvas.y - 16f;

            // Flip left or up if near screen edge so card never clips.
            if (targetPos.x > maxX)
            {
                targetPos.x = localPoint.x - cardSize.x - Mathf.Abs(cursorOffset.x);
            }
            if (targetPos.y < minY)
            {
                targetPos.y = localPoint.y + cardSize.y + Mathf.Abs(cursorOffset.y);
            }

            targetPos.x = Mathf.Clamp(targetPos.x, minX, Mathf.Max(minX, maxX));
            targetPos.y = Mathf.Clamp(targetPos.y, minY, Mathf.Max(minY, maxY));

            cardRect.anchoredPosition = targetPos;
        }
    }
}
