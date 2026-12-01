using UnityEngine;

namespace StarDrifter.Core
{
    [System.Serializable]
    public class StarPlacement
    {
        [SerializeField] private string starId;
        [SerializeField] private StarType type;
        [SerializeField] private Vector2 position;

        public string StarId => starId;
        public StarType Type => type;
        public Vector2 Position => position;
    }

    [CreateAssetMenu(fileName = "Level_", menuName = "Star Drifter/Level Data")]
    public class LevelData : ScriptableObject
    {
        [SerializeField] private string levelId;
        [SerializeField] private int lineBudget;
        [SerializeField] private int par;
        [SerializeField] private StarPlacement[] stars = System.Array.Empty<StarPlacement>();
        [SerializeField] private string figureName;

        public string LevelId => levelId;
        public int LineBudget => lineBudget;
        public int Par => par;
        public StarPlacement[] Stars => stars;
        public string FigureName => figureName;
    }
}
