using System.Collections.Generic;
using UnityEngine;

namespace StarDrifter.Data
{
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Star Drifter/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] private StarVisualConfig visualConfig;
        [SerializeField] private List<LevelData> levels = new List<LevelData>();

        public StarVisualConfig VisualConfig => visualConfig;
        public IReadOnlyList<LevelData> Levels => levels;
        public int LevelCount => levels != null ? levels.Count : 0;

        public void Configure(StarVisualConfig config, List<LevelData> orderedLevels)
        {
            visualConfig = config;
            levels = orderedLevels ?? new List<LevelData>();
        }

        public LevelData GetLevel(int levelNumber)
        {
            if (levels == null || levels.Count == 0)
            {
                return null;
            }

            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] != null && levels[i].LevelNumber == levelNumber)
                {
                    return levels[i];
                }
            }

            int idx = Mathf.Clamp(levelNumber - 1, 0, levels.Count - 1);
            return levels[idx];
        }
    }
}
