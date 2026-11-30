using UnityEngine;

namespace StarDrifter.Core
{
    [System.Serializable]
    public class StarPlacement
    {
        [SerializeField] private string _starId;
        [SerializeField] private StarType _type;
        [SerializeField] private Vector2 _position;

        public string StarId => _starId;
        public StarType Type => _type;
        public Vector2 Position => _position;
    }

    [CreateAssetMenu(fileName = "Level_", menuName = "Star Drifter/Level Data")]
    public class LevelData : ScriptableObject
    {
        [SerializeField] private string _levelId;
        [SerializeField] private int _lineBudget;
        [SerializeField] private int _par;
        [SerializeField] private StarPlacement[] _stars = System.Array.Empty<StarPlacement>();
        [SerializeField] private string _figureName;

        public string LevelId => _levelId;
        public int LineBudget => _lineBudget;
        public int Par => _par;
        public StarPlacement[] Stars => _stars;
        public string FigureName => _figureName;
    }
}
