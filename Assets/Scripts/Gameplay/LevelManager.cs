using System;
using System.Collections;
using System.Collections.Generic;
using StarDrifter.Audio;
using StarDrifter.Core;
using StarDrifter.Data;
using StarDrifter.UI;
using UnityEngine;

namespace StarDrifter.Gameplay
{
    /// <summary>
    /// Controls the active puzzle level: spawns stars, tracks moves/budget/undo,
    /// runs bottom-to-top logic evaluation, animates rising light waves + musical notes,
    /// and reveals the constellation upon solving.
    /// </summary>
    public sealed class LevelManager : MonoBehaviour
    {
        [Serializable]
        private struct NetworkSnapshot
        {
            public List<LinkEdge> Links;
            public bool[] PulsarLatched;
            public int Moves;
        }

        [Header("Prefabs & Config")]
        [SerializeField] private StarNode starNodePrefab;
        [SerializeField] private ConstellationLink linkPrefab;
        [SerializeField] private StarVisualConfig fallbackVisualConfig;
        [SerializeField] private LevelData fallbackLevelData;

        [Header("Scene Visual References")]
        [SerializeField] private Transform starsContainer;
        [SerializeField] private Transform linksContainer;
        [SerializeField] private SpriteRenderer constellationFigureRenderer;
        [SerializeField] private LevelHUDController hudController;

        [Header("Light Propagation Timing")]
        [SerializeField] private float tierStepDelay = 0.14f;
        [SerializeField] private float linkTravelDuration = 0.18f;

        private LevelData _levelData;
        private StarVisualConfig _visualConfig;

        private readonly List<StarEvalNode> _evalNodes = new List<StarEvalNode>();
        private readonly List<StarNode> _starNodes = new List<StarNode>();
        private readonly List<LinkEdge> _links = new List<LinkEdge>();
        private readonly List<ConstellationLink> _linkObjects = new List<ConstellationLink>();
        private readonly Stack<NetworkSnapshot> _undoStack = new Stack<NetworkSnapshot>();

        private bool[] _pulsarLatched = Array.Empty<bool>();
        private int _moves;
        private bool _isPaused;
        private bool _isLevelCompleted;
        private Coroutine _propagationRoutine;

        public bool IsPaused => _isPaused;
        public bool IsLevelCompleted => _isLevelCompleted;
        public bool IsInputLocked => _isPaused || _isLevelCompleted;
        public float MaxLinkDistance => _levelData != null ? _levelData.MaxLinkDistance : 0f;
        public int Moves => _moves;
        public int LinesUsed => _links.Count;
        public int LineBudget => _levelData != null ? _levelData.LineBudget : 0;
        public LevelData ActiveLevel => _levelData;

        private void Start()
        {
            LoadActiveLevel();
        }

        public void LoadActiveLevel()
        {
            GameManager gm = GameManager.EnsureInstance();
            _levelData = gm.GetCurrentLevelData();
            if (_levelData == null)
            {
                _levelData = fallbackLevelData;
            }

            _visualConfig = gm.Catalog != null && gm.Catalog.VisualConfig != null
                ? gm.Catalog.VisualConfig
                : fallbackVisualConfig;

            if (_levelData == null)
            {
                Debug.LogError("[LevelManager] No LevelData found to load.");
                return;
            }

            BuildLevel(_levelData);
        }

        private void BuildLevel(LevelData data)
        {
            ClearExistingObjects();

            _moves = 0;
            _isPaused = false;
            _isLevelCompleted = false;
            _undoStack.Clear();

            IReadOnlyList<StarPlacement> placements = data.Stars;
            _pulsarLatched = new bool[placements.Count];

            for (int i = 0; i < placements.Count; i++)
            {
                StarPlacement p = placements[i];
                _evalNodes.Add(new StarEvalNode(i, p.starType, p.position, p.startLit));

                StarNode node = Instantiate(starNodePrefab, starsContainer);
                StarVisualEntry visual = default;
                if (_visualConfig != null)
                {
                    _visualConfig.TryGetEntry(p.starType, out visual);
                }

                node.Initialize(i, p, visual);
                _starNodes.Add(node);
            }

            if (constellationFigureRenderer != null)
            {
                constellationFigureRenderer.sprite = data.ConstellationFigure;
                Color c = constellationFigureRenderer.color;
                c.a = 0f;
                constellationFigureRenderer.color = c;
                constellationFigureRenderer.enabled = data.ConstellationFigure != null;
            }

            RefreshHud();
            if (hudController != null)
            {
                hudController.ShowStoryBanner(data.StoryCaption);
            }

            EvaluateAndAnimate(animateWave: false);
        }

        public LinkRejectionReason PreviewValidateLink(int fromIndex, int toIndex)
        {
            if (_levelData == null)
            {
                return LinkRejectionReason.NotUpward;
            }

            return StarNetworkEvaluator.ValidateLink(
                _evalNodes,
                _links,
                fromIndex,
                toIndex,
                _levelData.LineBudget,
                _levelData.MaxLinkDistance);
        }

        public bool TryAddLink(int fromIndex, int toIndex, out LinkRejectionReason rejection)
        {
            rejection = PreviewValidateLink(fromIndex, toIndex);
            if (rejection != LinkRejectionReason.None)
            {
                if (fromIndex >= 0 && fromIndex < _starNodes.Count)
                {
                    _starNodes[fromIndex].PlayRejectShake();
                }
                if (toIndex >= 0 && toIndex < _starNodes.Count && toIndex != fromIndex)
                {
                    _starNodes[toIndex].PlayRejectShake();
                }

                AudioManager.EnsureInstance().PlayInvalidLink();
                if (hudController != null)
                {
                    hudController.ShowFeedback(StarNetworkEvaluator.GetRejectionMessage(rejection));
                }
                return false;
            }

            PushUndoSnapshot();

            LinkEdge edge = new LinkEdge(fromIndex, toIndex);
            _links.Add(edge);

            ConstellationLink linkObj = Instantiate(linkPrefab, linksContainer);
            linkObj.Initialize(
                fromIndex,
                toIndex,
                _evalNodes[fromIndex].Position,
                _evalNodes[toIndex].Position);
            _linkObjects.Add(linkObj);

            _moves++;
            AudioManager.EnsureInstance().PlayValidLink();
            RefreshHud();
            EvaluateAndAnimate(animateWave: true);
            return true;
        }

        public void RemoveLink(int fromIndex, int toIndex)
        {
            int idx = _links.FindIndex(e => e.FromIndex == fromIndex && e.ToIndex == toIndex);
            if (idx < 0)
            {
                return;
            }

            PushUndoSnapshot();

            _links.RemoveAt(idx);
            ConstellationLink linkObj = _linkObjects[idx];
            _linkObjects.RemoveAt(idx);
            if (linkObj != null)
            {
                Destroy(linkObj.gameObject);
            }

            _moves++;
            AudioManager.EnsureInstance().PlayRemoveLink();
            RefreshHud();
            EvaluateAndAnimate(animateWave: true);
        }

        public void Undo()
        {
            if (IsInputLocked || _undoStack.Count == 0)
            {
                return;
            }

            NetworkSnapshot snapshot = _undoStack.Pop();
            RestoreSnapshot(snapshot);
            AudioManager.EnsureInstance().PlayUiClick();
        }

        public void ResetLevel()
        {
            if (_levelData == null)
            {
                return;
            }

            if (_propagationRoutine != null)
            {
                StopCoroutine(_propagationRoutine);
                _propagationRoutine = null;
            }

            _undoStack.Clear();
            ClearLinksOnly();
            _moves = 0;
            _isLevelCompleted = false;
            _pulsarLatched = new bool[_evalNodes.Count];

            if (constellationFigureRenderer != null)
            {
                Color c = constellationFigureRenderer.color;
                c.a = 0f;
                constellationFigureRenderer.color = c;
            }

            AudioManager.EnsureInstance().PlayRemoveLink();
            RefreshHud();
            EvaluateAndAnimate(animateWave: false);
        }

        public void TogglePause()
        {
            if (_isLevelCompleted)
            {
                return;
            }

            _isPaused = !_isPaused;
            if (hudController != null)
            {
                hudController.SetPauseMenuVisible(_isPaused);
            }
            AudioManager.EnsureInstance().PlayUiClick();
        }

        public void SetPaused(bool paused)
        {
            if (_isLevelCompleted)
            {
                return;
            }

            _isPaused = paused;
            if (hudController != null)
            {
                hudController.SetPauseMenuVisible(_isPaused);
            }
        }

        private void PushUndoSnapshot()
        {
            bool[] latchedCopy = new bool[_pulsarLatched.Length];
            Array.Copy(_pulsarLatched, latchedCopy, _pulsarLatched.Length);

            _undoStack.Push(new NetworkSnapshot
            {
                Links = new List<LinkEdge>(_links),
                PulsarLatched = latchedCopy,
                Moves = _moves
            });
        }

        private void RestoreSnapshot(NetworkSnapshot snapshot)
        {
            ClearLinksOnly();

            _moves = snapshot.Moves;
            _pulsarLatched = new bool[snapshot.PulsarLatched.Length];
            Array.Copy(snapshot.PulsarLatched, _pulsarLatched, snapshot.PulsarLatched.Length);

            for (int i = 0; i < snapshot.Links.Count; i++)
            {
                LinkEdge edge = snapshot.Links[i];
                _links.Add(edge);

                ConstellationLink linkObj = Instantiate(linkPrefab, linksContainer);
                linkObj.Initialize(
                    edge.FromIndex,
                    edge.ToIndex,
                    _evalNodes[edge.FromIndex].Position,
                    _evalNodes[edge.ToIndex].Position);
                _linkObjects.Add(linkObj);
            }

            RefreshHud();
            EvaluateAndAnimate(animateWave: false);
        }

        private void EvaluateAndAnimate(bool animateWave)
        {
            NetworkEvalResult result = StarNetworkEvaluator.Evaluate(_evalNodes, _links, _pulsarLatched);
            _pulsarLatched = result.PulsarLatched;

            for (int i = 0; i < _starNodes.Count; i++)
            {
                _starNodes[i].SetInputSlotCount(result.IncomingCounts[i]);
            }

            if (_propagationRoutine != null)
            {
                StopCoroutine(_propagationRoutine);
                _propagationRoutine = null;
            }

            if (!animateWave || !gameObject.activeInHierarchy)
            {
                ApplyResultImmediately(result);
                return;
            }

            _propagationRoutine = StartCoroutine(AnimatePropagationRoutine(result));
        }

        private void ApplyResultImmediately(NetworkEvalResult result)
        {
            for (int i = 0; i < _starNodes.Count; i++)
            {
                _starNodes[i].SetLitVisual(result.StarLit[i], result.PulsarLatched[i], false);
            }

            for (int i = 0; i < _linkObjects.Count; i++)
            {
                _linkObjects[i].SetLightState(result.LinkCarryingLight[i], false);
            }

            if (result.TargetLit && !_isLevelCompleted)
            {
                HandleLevelSolved();
            }
        }

        private IEnumerator AnimatePropagationRoutine(NetworkEvalResult result)
        {
            // Sort stars bottom-to-top so light appears to climb and sing upward in height order.
            List<int> heightOrder = new List<int>(_starNodes.Count);
            for (int i = 0; i < _starNodes.Count; i++)
            {
                heightOrder.Add(i);
            }
            heightOrder.Sort((a, b) =>
            {
                int cmp = _evalNodes[a].Position.y.CompareTo(_evalNodes[b].Position.y);
                return cmp != 0 ? cmp : _evalNodes[a].Position.x.CompareTo(_evalNodes[b].Position.x);
            });

            // Group stars by approximate Y-tier so same-height stars shimmer together cleanly.
            int litMelodyStep = 0;
            int idx = 0;
            while (idx < heightOrder.Count)
            {
                float tierY = _evalNodes[heightOrder[idx]].Position.y;
                bool tierPlayedNote = false;

                while (idx < heightOrder.Count && Mathf.Abs(_evalNodes[heightOrder[idx]].Position.y - tierY) < 0.25f)
                {
                    int starIdx = heightOrder[idx];
                    bool wasLit = _starNodes[starIdx].IsLit;
                    bool nowLit = result.StarLit[starIdx];

                    _starNodes[starIdx].SetLitVisual(nowLit, result.PulsarLatched[starIdx], nowLit);

                    if (nowLit && (_evalNodes[starIdx].Type != StarType.Source || !wasLit))
                    {
                        if (!tierPlayedNote)
                        {
                            AudioManager.EnsureInstance().PlayScaleNote(litMelodyStep, 0.55f);
                            tierPlayedNote = true;
                            litMelodyStep++;
                        }
                    }

                    // Animate outgoing links from this star upward.
                    for (int l = 0; l < _links.Count; l++)
                    {
                        if (_links[l].FromIndex == starIdx)
                        {
                            _linkObjects[l].SetLightState(result.LinkCarryingLight[l], true, linkTravelDuration);
                        }
                    }

                    idx++;
                }

                yield return new WaitForSeconds(tierStepDelay);
            }

            _propagationRoutine = null;

            if (result.TargetLit && !_isLevelCompleted)
            {
                HandleLevelSolved();
            }
        }

        private void HandleLevelSolved()
        {
            _isLevelCompleted = true;
            int earnedStars = GameManager.EnsureInstance().CompleteCurrentLevel(_moves);
            AudioManager.EnsureInstance().PlayCompletionMelody();

            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(RevealConstellationAndShowCompleteRoutine(earnedStars));
            }
        }

        private IEnumerator RevealConstellationAndShowCompleteRoutine(int earnedStars)
        {
            if (constellationFigureRenderer != null && _levelData != null && _levelData.ConstellationFigure != null)
            {
                constellationFigureRenderer.enabled = true;
                const float fadeDuration = 0.75f;
                float elapsed = 0f;
                Color c = constellationFigureRenderer.color;
                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    c.a = Mathf.Lerp(0f, 0.88f, Mathf.Clamp01(elapsed / fadeDuration));
                    constellationFigureRenderer.color = c;
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(0.4f);
            }

            if (hudController != null && _levelData != null)
            {
                hudController.ShowLevelComplete(
                    _levelData.LevelNumber,
                    _levelData.ConstellationName,
                    _moves,
                    _levelData.OptimalMoves,
                    earnedStars,
                    _levelData.ConstellationFigure);
            }
        }

        private void RefreshHud()
        {
            if (hudController == null || _levelData == null)
            {
                return;
            }

            int projectedStars = _levelData.CalculateStarRating(_moves);
            int linesLeft = Mathf.Max(0, _levelData.LineBudget - _links.Count);
            hudController.UpdateHud(
                _levelData.LevelNumber,
                _levelData.LevelTitle,
                _moves,
                _levelData.OptimalMoves,
                linesLeft,
                _levelData.LineBudget,
                projectedStars,
                _undoStack.Count > 0);
        }

        private void ClearLinksOnly()
        {
            _links.Clear();
            for (int i = 0; i < _linkObjects.Count; i++)
            {
                if (_linkObjects[i] != null)
                {
                    Destroy(_linkObjects[i].gameObject);
                }
            }
            _linkObjects.Clear();
        }

        private void ClearExistingObjects()
        {
            ClearLinksOnly();
            _evalNodes.Clear();

            for (int i = 0; i < _starNodes.Count; i++)
            {
                if (_starNodes[i] != null)
                {
                    Destroy(_starNodes[i].gameObject);
                }
            }
            _starNodes.Clear();
        }
    }
}
