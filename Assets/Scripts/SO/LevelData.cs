using System;
using System.Collections.Generic;
using StarDrifter.Core;
using UnityEngine;

namespace StarDrifter.Data
{
    /// <summary>
    /// Serializable placement for one star in a level sky.
    /// </summary>
    [Serializable]
    public struct StarPlacement
    {
        public StarType starType;
        public Vector2 position;
        public bool startLit;

        public StarPlacement(StarType starType, Vector2 position, bool startLit = false)
        {
            this.starType = starType;
            this.position = position;
            this.startLit = startLit;
        }
    }

    /// <summary>
    /// Data-driven definition for a single Star Drifter puzzle level.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_01", menuName = "Star Drifter/Level Data")]
    public sealed class LevelData : ScriptableObject
    {
        [Header("Identity & Narrative")]
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private string levelTitle = "First Spark";
        [SerializeField] private string constellationName = "The Lantern";
        [TextArea(1, 3)]
        [SerializeField] private string storyCaption = "A single spark waits in the silent sky.";

        [Header("Puzzle Rules & Constraints")]
        [SerializeField] private int lineBudget = 1;
        [SerializeField] private int optimalMoves = 1;
        [SerializeField] private float maxLinkDistance = 3.8f;

        [Header("Stars")]
        [SerializeField] private List<StarPlacement> stars = new List<StarPlacement>();

        [Header("Constellation Reveal & Level Map")]
        [SerializeField] private Sprite constellationFigure;
        [SerializeField] private Vector2 mapNormalizedPosition = new Vector2(0.5f, 0.5f);
        [SerializeField] private List<Vector2> optimalVisualSegments = new List<Vector2>();

        public int LevelNumber => levelNumber;
        public string LevelTitle => levelTitle;
        public string ConstellationName => constellationName;
        public string StoryCaption => storyCaption;
        public int LineBudget => lineBudget;
        public int OptimalMoves => optimalMoves;
        public float MaxLinkDistance => maxLinkDistance;
        public IReadOnlyList<StarPlacement> Stars => stars;
        public Sprite ConstellationFigure => constellationFigure;
        public Vector2 MapNormalizedPosition => mapNormalizedPosition;

        public void Configure(
            int number,
            string title,
            string constellation,
            string caption,
            int budget,
            int optimal,
            float maxDist,
            List<StarPlacement> placements,
            Vector2 mapPos,
            Sprite figure = null)
        {
            levelNumber = number;
            levelTitle = title;
            constellationName = constellation;
            storyCaption = caption;
            lineBudget = budget;
            optimalMoves = optimal;
            maxLinkDistance = maxDist;
            stars = placements ?? new List<StarPlacement>();
            mapNormalizedPosition = mapPos;
            if (figure != null)
            {
                constellationFigure = figure;
            }
        }

        public void SetConstellationFigure(Sprite figure)
        {
            constellationFigure = figure;
        }

        /// <summary>
        /// Computes 1 to 3 star rating based on moves used vs optimal moves (GDD Section 3.4).
        /// </summary>
        public int CalculateStarRating(int movesUsed)
        {
            if (movesUsed <= optimalMoves)
            {
                return 3;
            }

            if (movesUsed <= optimalMoves + 1)
            {
                return 2;
            }

            return 1;
        }
    }
}
