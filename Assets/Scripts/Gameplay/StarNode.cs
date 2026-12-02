using System.Collections;
using StarDrifter.Core;
using StarDrifter.Data;
using UnityEngine;

namespace StarDrifter.Gameplay
{
    /// <summary>
    /// Interactive 2D star node on the puzzle sky. Handles sprite state swaps, pixel-friendly glow/pulse,
    /// input capacity dots, reach indicator ring, and invalid-action shake feedback.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(CircleCollider2D))]
    public sealed class StarNode : MonoBehaviour
    {
        [Header("Visual Sub-Components")]
        [SerializeField] private SpriteRenderer iconRenderer;
        [SerializeField] private SpriteRenderer glowRenderer;
        [SerializeField] private SpriteRenderer rangeRingRenderer;
        [SerializeField] private SpriteRenderer[] inputSlotDots;

        [Header("Animation Settings")]
        [SerializeField] private float baseScale = 1.15f;
        [SerializeField] private float hoverScaleMultiplier = 1.12f;
        [SerializeField] private float pulseDuration = 0.28f;

        private StarVisualEntry _visualEntry;
        private Coroutine _pulseRoutine;
        private Coroutine _shakeRoutine;
        private Vector3 _originLocalPos;
        private bool _isHovered;

        public int StarIndex { get; private set; }
        public StarType Type { get; private set; }
        public Vector2 Position2D { get; private set; }
        public bool StartLit { get; private set; }
        public bool IsLit { get; private set; }
        public bool IsPulsarLatched { get; private set; }
        public int ConnectedInputs { get; private set; }
        public int MaxInputs { get; private set; }
        public StarVisualEntry VisualEntry => _visualEntry;

        private void Awake()
        {
            if (iconRenderer == null)
            {
                iconRenderer = GetComponent<SpriteRenderer>();
            }
        }

        public void Initialize(
            int index,
            StarPlacement placement,
            StarVisualEntry visualEntry)
        {
            StarIndex = index;
            Type = placement.starType;
            Position2D = placement.position;
            StartLit = placement.startLit;
            _visualEntry = visualEntry;
            MaxInputs = StarNetworkEvaluator.GetMaxInputs(Type);

            transform.position = new Vector3(placement.position.x, placement.position.y, 0f);
            _originLocalPos = transform.localPosition;
            transform.localScale = Vector3.one * baseScale;
            gameObject.name = $"Star_{index:00}_{Type}";

            if (rangeRingRenderer != null)
            {
                rangeRingRenderer.enabled = false;
            }

            SetInputSlotCount(0);
            SetLitVisual(Type == StarType.Source && StartLit, false, false);
        }

        public void SetLitVisual(bool lit, bool latched, bool playPulse)
        {
            bool changed = IsLit != lit;
            IsLit = lit;
            IsPulsarLatched = latched;

            if (iconRenderer != null)
            {
                Sprite targetSprite = lit ? _visualEntry.onSprite : _visualEntry.offSprite;
                if (targetSprite != null)
                {
                    iconRenderer.sprite = targetSprite;
                }

                iconRenderer.color = lit
                    ? (_visualEntry.litTint.a > 0f ? _visualEntry.litTint : Color.white)
                    : (_visualEntry.darkTint.a > 0f ? _visualEntry.darkTint : new Color(0.75f, 0.80f, 0.90f, 1f));
            }

            if (glowRenderer != null)
            {
                glowRenderer.enabled = lit;
                if (lit)
                {
                    Color glowCol = Type == StarType.Pulsar && latched
                        ? new Color(1.0f, 0.85f, 0.35f, 0.42f)
                        : new Color(1.0f, 0.90f, 0.35f, 0.35f);
                    glowRenderer.color = glowCol;
                }
            }

            if (playPulse && changed && lit && gameObject.activeInHierarchy)
            {
                if (_pulseRoutine != null)
                {
                    StopCoroutine(_pulseRoutine);
                }
                _pulseRoutine = StartCoroutine(PulseRoutine());
            }
        }

        public void SetInputSlotCount(int connectedInputs)
        {
            ConnectedInputs = connectedInputs;
            if (inputSlotDots == null || inputSlotDots.Length == 0)
            {
                return;
            }

            for (int i = 0; i < inputSlotDots.Length; i++)
            {
                SpriteRenderer dot = inputSlotDots[i];
                if (dot == null)
                {
                    continue;
                }

                bool visible = i < MaxInputs;
                dot.enabled = visible;
                if (visible)
                {
                    dot.color = i < connectedInputs
                        ? new Color(1f, 0.90f, 0.35f, 1f)
                        : new Color(0.35f, 0.45f, 0.62f, 0.75f);
                }
            }
        }

        public void SetHovered(bool hovered)
        {
            if (_isHovered == hovered)
            {
                return;
            }

            _isHovered = hovered;
            float targetScale = baseScale * (hovered ? hoverScaleMultiplier : 1f);
            transform.localScale = Vector3.one * targetScale;
        }

        public void SetRangeRingVisible(bool visible, float worldRadius)
        {
            if (rangeRingRenderer == null)
            {
                return;
            }

            if (!visible || worldRadius <= 0f)
            {
                rangeRingRenderer.enabled = false;
                return;
            }

            rangeRingRenderer.enabled = true;
            // Range ring sprite is 1 world unit diameter (radius 0.5) before scaling; compensate for StarNode scale.
            float compensated = (worldRadius * 2f) / Mathf.Max(0.01f, transform.localScale.x);
            rangeRingRenderer.transform.localScale = new Vector3(compensated, compensated, 1f);
            rangeRingRenderer.color = new Color(0.55f, 0.72f, 0.98f, 0.18f);
        }

        public void PlayRejectShake()
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                transform.localPosition = _originLocalPos;
            }
            _shakeRoutine = StartCoroutine(ShakeRoutine());
        }

        private IEnumerator PulseRoutine()
        {
            float elapsed = 0f;
            float startScale = baseScale * (_isHovered ? hoverScaleMultiplier : 1f);
            float peakScale = startScale * 1.24f;

            while (elapsed < pulseDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / pulseDuration);
                float bump = Mathf.Sin(t * Mathf.PI);
                transform.localScale = Vector3.one * Mathf.Lerp(startScale, peakScale, bump);
                yield return null;
            }

            transform.localScale = Vector3.one * (baseScale * (_isHovered ? hoverScaleMultiplier : 1f));
            _pulseRoutine = null;
        }

        private IEnumerator ShakeRoutine()
        {
            const float duration = 0.22f;
            const float amplitude = 0.11f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float damping = 1f - Mathf.Clamp01(elapsed / duration);
                float offsetX = Mathf.Sin(elapsed * 55f) * amplitude * damping;
                transform.localPosition = _originLocalPos + new Vector3(offsetX, 0f, 0f);
                yield return null;
            }

            transform.localPosition = _originLocalPos;
            _shakeRoutine = null;
        }
    }
}
