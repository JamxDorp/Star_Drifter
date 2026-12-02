using System.Collections;
using UnityEngine;

namespace StarDrifter.Gameplay
{
    /// <summary>
    /// Visual and clickable constellation link connecting a lower star to a higher star.
    /// Glows gold when carrying light and stays dim when unpowered, with an upward light pulse orb.
    /// </summary>
    [RequireComponent(typeof(LineRenderer), typeof(EdgeCollider2D))]
    public sealed class ConstellationLink : MonoBehaviour
    {
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private EdgeCollider2D edgeCollider;
        [SerializeField] private SpriteRenderer lightPulseOrb;

        [Header("Colors & Width")]
        [SerializeField] private Color litColor = new Color(1.0f, 0.88f, 0.30f, 0.96f);
        [SerializeField] private Color darkColor = new Color(0.35f, 0.47f, 0.68f, 0.72f);
        [SerializeField] private Color hoverDeleteColor = new Color(1.0f, 0.45f, 0.45f, 0.95f);
        [SerializeField] private float normalWidth = 0.075f;
        [SerializeField] private float litWidth = 0.095f;
        [SerializeField] private float colliderRadius = 0.16f;

        private Coroutine _fadeRoutine;
        private Coroutine _pulseRoutine;
        private bool _isHoveredForDelete;

        public int FromIndex { get; private set; }
        public int ToIndex { get; private set; }
        public Vector2 StartPos { get; private set; }
        public Vector2 EndPos { get; private set; }
        public bool IsCarryingLight { get; private set; }

        private void Awake()
        {
            if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
            if (edgeCollider == null) edgeCollider = GetComponent<EdgeCollider2D>();
        }

        public void Initialize(int fromIndex, int toIndex, Vector2 startPos, Vector2 endPos)
        {
            FromIndex = fromIndex;
            ToIndex = toIndex;
            StartPos = startPos;
            EndPos = endPos;
            gameObject.name = $"Link_{fromIndex:00}_to_{toIndex:00}";

            if (lineRenderer != null)
            {
                lineRenderer.useWorldSpace = true;
                lineRenderer.positionCount = 2;
                lineRenderer.SetPosition(0, new Vector3(startPos.x, startPos.y, 0f));
                lineRenderer.SetPosition(1, new Vector3(endPos.x, endPos.y, 0f));
                lineRenderer.startWidth = normalWidth;
                lineRenderer.endWidth = normalWidth;
            }

            if (edgeCollider != null)
            {
                edgeCollider.points = new[] { startPos, endPos };
                edgeCollider.edgeRadius = colliderRadius;
            }

            if (lightPulseOrb != null)
            {
                lightPulseOrb.enabled = false;
            }

            ApplyCurrentColors(0f);
            if (gameObject.activeInHierarchy)
            {
                _fadeRoutine = StartCoroutine(FadeInRoutine());
            }
            else
            {
                ApplyCurrentColors(1f);
            }
        }

        public void SetLightState(bool carryingLight, bool animateTravelPulse, float travelDuration = 0.22f)
        {
            IsCarryingLight = carryingLight;
            if (_fadeRoutine == null)
            {
                ApplyCurrentColors(1f);
            }

            if (animateTravelPulse && carryingLight && lightPulseOrb != null && gameObject.activeInHierarchy)
            {
                if (_pulseRoutine != null)
                {
                    StopCoroutine(_pulseRoutine);
                }
                _pulseRoutine = StartCoroutine(TravelPulseRoutine(travelDuration));
            }
        }

        public void SetHoveredForDelete(bool hovered)
        {
            if (_isHoveredForDelete == hovered)
            {
                return;
            }

            _isHoveredForDelete = hovered;
            ApplyCurrentColors(1f);
        }

        private void ApplyCurrentColors(float alphaMultiplier)
        {
            if (lineRenderer == null)
            {
                return;
            }

            Color baseColor = _isHoveredForDelete
                ? hoverDeleteColor
                : (IsCarryingLight ? litColor : darkColor);

            baseColor.a *= alphaMultiplier;
            lineRenderer.startColor = baseColor;
            lineRenderer.endColor = baseColor;

            float width = _isHoveredForDelete ? litWidth * 1.15f : (IsCarryingLight ? litWidth : normalWidth);
            lineRenderer.startWidth = width;
            lineRenderer.endWidth = width;
        }

        private IEnumerator FadeInRoutine()
        {
            const float duration = 0.16f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                ApplyCurrentColors(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            ApplyCurrentColors(1f);
            _fadeRoutine = null;
        }

        private IEnumerator TravelPulseRoutine(float duration)
        {
            lightPulseOrb.enabled = true;
            lightPulseOrb.color = new Color(1f, 0.96f, 0.55f, 1f);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
                Vector2 pos = Vector2.Lerp(StartPos, EndPos, t);
                lightPulseOrb.transform.position = new Vector3(pos.x, pos.y, -0.1f);
                yield return null;
            }

            lightPulseOrb.enabled = false;
            _pulseRoutine = null;
        }
    }
}
