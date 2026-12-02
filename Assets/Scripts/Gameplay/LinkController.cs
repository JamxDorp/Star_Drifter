using System.Collections;
using StarDrifter.Core;
using StarDrifter.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace StarDrifter.Gameplay
{
    /// <summary>
    /// Handles mouse click-and-drag constellation drawing, click-to-remove links,
    /// hover rule card updates, snap-back visual feedback, and keyboard shortcuts (Ctrl+Z, R, Esc).
    /// </summary>
    public sealed class LinkController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private HoverRuleCardUI hoverRuleCard;
        [SerializeField] private LineRenderer previewLine;

        [Header("Preview Colors")]
        [SerializeField] private Color validPreviewColor = new Color(1.0f, 0.90f, 0.35f, 0.85f);
        [SerializeField] private Color invalidPreviewColor = new Color(0.95f, 0.38f, 0.38f, 0.85f);

        private StarNode _dragStartStar;
        private StarNode _hoveredStar;
        private ConstellationLink _hoveredLink;
        private Coroutine _snapBackRoutine;
        private bool _isDragging;

        private void Awake()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (previewLine != null)
            {
                previewLine.positionCount = 2;
                previewLine.enabled = false;
            }
        }

        private void Update()
        {
            if (levelManager == null)
            {
                return;
            }

            HandleKeyboardShortcuts();

            if (levelManager.IsInputLocked)
            {
                CancelDragVisuals();
                ClearHover();
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || mainCamera == null)
            {
                return;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            Vector2 worldPos = mainCamera.ScreenToWorldPoint(screenPos);
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (_isDragging)
            {
                UpdateDragging(mouse, worldPos, screenPos);
            }
            else
            {
                if (pointerOverUi)
                {
                    ClearHover();
                    return;
                }

                UpdateHover(worldPos, screenPos);

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    HandlePointerDown(worldPos);
                }
            }
        }

        private void HandleKeyboardShortcuts()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame)
            {
                levelManager.TogglePause();
                return;
            }

            if (levelManager.IsInputLocked)
            {
                return;
            }

            bool ctrlPressed = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            if (ctrlPressed && kb.zKey.wasPressedThisFrame)
            {
                levelManager.Undo();
                return;
            }

            if (kb.rKey.wasPressedThisFrame)
            {
                levelManager.ResetLevel();
            }
        }

        private void UpdateHover(Vector2 worldPos, Vector2 screenPos)
        {
            StarNode hitStar = RaycastStar(worldPos);
            if (_hoveredStar != hitStar)
            {
                if (_hoveredStar != null)
                {
                    _hoveredStar.SetHovered(false);
                }

                _hoveredStar = hitStar;
                if (_hoveredStar != null)
                {
                    _hoveredStar.SetHovered(true);
                }
            }

            if (_hoveredStar != null)
            {
                if (hoverRuleCard != null)
                {
                    hoverRuleCard.ShowForStar(_hoveredStar, screenPos);
                }

                if (_hoveredLink != null)
                {
                    _hoveredLink.SetHoveredForDelete(false);
                    _hoveredLink = null;
                }
                return;
            }

            if (hoverRuleCard != null)
            {
                hoverRuleCard.Hide();
            }

            ConstellationLink hitLink = RaycastLink(worldPos);
            if (_hoveredLink != hitLink)
            {
                if (_hoveredLink != null)
                {
                    _hoveredLink.SetHoveredForDelete(false);
                }

                _hoveredLink = hitLink;
                if (_hoveredLink != null)
                {
                    _hoveredLink.SetHoveredForDelete(true);
                }
            }
        }

        private void HandlePointerDown(Vector2 worldPos)
        {
            StarNode star = RaycastStar(worldPos);
            if (star != null)
            {
                if (_snapBackRoutine != null)
                {
                    StopCoroutine(_snapBackRoutine);
                    _snapBackRoutine = null;
                }

                _dragStartStar = star;
                _isDragging = true;
                _dragStartStar.SetRangeRingVisible(true, levelManager.MaxLinkDistance);

                if (hoverRuleCard != null)
                {
                    hoverRuleCard.Hide();
                }

                if (previewLine != null)
                {
                    previewLine.enabled = true;
                    previewLine.positionCount = 2;
                    previewLine.SetPosition(0, star.Position2D);
                    previewLine.SetPosition(1, worldPos);
                    SetPreviewColor(validPreviewColor);
                }
                return;
            }

            ConstellationLink link = RaycastLink(worldPos);
            if (link != null)
            {
                link.SetHoveredForDelete(false);
                _hoveredLink = null;
                levelManager.RemoveLink(link.FromIndex, link.ToIndex);
            }
        }

        private void UpdateDragging(Mouse mouse, Vector2 worldPos, Vector2 screenPos)
        {
            StarNode candidateEnd = RaycastStar(worldPos);
            Vector2 endPoint = candidateEnd != null ? candidateEnd.Position2D : worldPos;

            if (previewLine != null)
            {
                previewLine.SetPosition(0, _dragStartStar.Position2D);
                previewLine.SetPosition(1, endPoint);

                bool isValid = true;
                if (candidateEnd != null && candidateEnd != _dragStartStar)
                {
                    isValid = levelManager.PreviewValidateLink(_dragStartStar.StarIndex, candidateEnd.StarIndex) == LinkRejectionReason.None;
                }
                else if (levelManager.MaxLinkDistance > 0f &&
                         Vector2.Distance(_dragStartStar.Position2D, endPoint) > levelManager.MaxLinkDistance)
                {
                    isValid = false;
                }

                SetPreviewColor(isValid ? validPreviewColor : invalidPreviewColor);
            }

            if (mouse.leftButton.wasReleasedThisFrame)
            {
                CompleteDrag(candidateEnd, endPoint);
            }
        }

        private void CompleteDrag(StarNode endStar, Vector2 releasePoint)
        {
            StarNode startStar = _dragStartStar;
            CancelDragVisuals();

            if (startStar == null || endStar == null || endStar == startStar)
            {
                return;
            }

            bool accepted = levelManager.TryAddLink(startStar.StarIndex, endStar.StarIndex, out _);
            if (!accepted && gameObject.activeInHierarchy)
            {
                _snapBackRoutine = StartCoroutine(PlaySnapBackRoutine(startStar.Position2D, releasePoint));
            }
        }

        private void CancelDragVisuals()
        {
            if (_dragStartStar != null)
            {
                _dragStartStar.SetRangeRingVisible(false, 0f);
                _dragStartStar = null;
            }

            _isDragging = false;
            if (previewLine != null && _snapBackRoutine == null)
            {
                previewLine.enabled = false;
            }
        }

        private void ClearHover()
        {
            if (_hoveredStar != null)
            {
                _hoveredStar.SetHovered(false);
                _hoveredStar = null;
            }

            if (_hoveredLink != null)
            {
                _hoveredLink.SetHoveredForDelete(false);
                _hoveredLink = null;
            }

            if (hoverRuleCard != null)
            {
                hoverRuleCard.Hide();
            }
        }

        private void SetPreviewColor(Color color)
        {
            if (previewLine == null)
            {
                return;
            }

            previewLine.startColor = color;
            previewLine.endColor = color;
        }

        private StarNode RaycastStar(Vector2 worldPos)
        {
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
            for (int i = 0; i < hits.Length; i++)
            {
                StarNode star = hits[i].GetComponent<StarNode>();
                if (star != null)
                {
                    return star;
                }
            }
            return null;
        }

        private ConstellationLink RaycastLink(Vector2 worldPos)
        {
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
            for (int i = 0; i < hits.Length; i++)
            {
                ConstellationLink link = hits[i].GetComponent<ConstellationLink>();
                if (link != null)
                {
                    return link;
                }
            }
            return null;
        }

        private IEnumerator PlaySnapBackRoutine(Vector2 start, Vector2 end)
        {
            if (previewLine == null)
            {
                yield break;
            }

            const float duration = 0.18f;
            float elapsed = 0f;
            previewLine.enabled = true;
            SetPreviewColor(invalidPreviewColor);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float shake = Mathf.Sin(elapsed * 60f) * 0.08f * (1f - t);
                Vector2 curEnd = Vector2.Lerp(end, start, t) + new Vector2(shake, 0f);
                previewLine.SetPosition(0, start);
                previewLine.SetPosition(1, curEnd);
                yield return null;
            }

            previewLine.enabled = false;
            _snapBackRoutine = null;
        }
    }
}
