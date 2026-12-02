using System;
using System.Collections.Generic;
using StarDrifter.Core;
using UnityEngine;

namespace StarDrifter.Data
{
    /// <summary>
    /// Visual sprites and jargon-free accessibility rule descriptions for a single star type.
    /// </summary>
    [Serializable]
    public struct StarVisualEntry
    {
        public StarType starType;
        public string displayName;
        [TextArea(1, 3)]
        public string shortRule;
        public Sprite onSprite;
        public Sprite offSprite;
        public Color litTint;
        public Color darkTint;
    }

    /// <summary>
    /// ScriptableObject mapping each StarType to its pixel-art sprites and hover card descriptions.
    /// </summary>
    [CreateAssetMenu(fileName = "StarVisualConfig", menuName = "Star Drifter/Star Visual Config")]
    public sealed class StarVisualConfig : ScriptableObject
    {
        [SerializeField] private List<StarVisualEntry> entries = new List<StarVisualEntry>();

        private Dictionary<StarType, StarVisualEntry> _lookup;

        private void OnEnable()
        {
            RebuildLookup();
        }

        public void SetEntries(List<StarVisualEntry> newEntries)
        {
            entries = newEntries ?? new List<StarVisualEntry>();
            RebuildLookup();
        }

        public bool TryGetEntry(StarType type, out StarVisualEntry entry)
        {
            if (_lookup == null || _lookup.Count != entries.Count)
            {
                RebuildLookup();
            }

            return _lookup.TryGetValue(type, out entry);
        }

        public IReadOnlyList<StarVisualEntry> Entries => entries;

        private void RebuildLookup()
        {
            _lookup = new Dictionary<StarType, StarVisualEntry>();
            if (entries == null)
            {
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                _lookup[entries[i].starType] = entries[i];
            }
        }
    }
}
