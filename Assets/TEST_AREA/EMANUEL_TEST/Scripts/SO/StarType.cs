using UnityEngine;

namespace StarDrifter.Core
{
    public enum StarKind
    {
        Source,
        OR,
        AND,
        XOR,
        Eclipse,
        Pulsar,
        Target
    }

    [CreateAssetMenu(fileName = "StarType_", menuName = "Star Drifter/Star Type")]
    public class StarType : ScriptableObject
    {
        [SerializeField] private StarKind _kind;
        [SerializeField] private string _displayName;
        [SerializeField] private int _maxInputs;
        [SerializeField] private int _maxOutputs;
        [SerializeField] private Color _color = Color.white;
        [SerializeField] private Sprite _sprite;

        public StarKind Kind => _kind;
        public string DisplayName => _displayName;
        public int MaxInputs => _maxInputs;
        public int MaxOutputs => _maxOutputs;
        public Color Color => _color;
        public Sprite Sprite => _sprite;
        public bool IsSource => _kind == StarKind.Source;
        public bool IsTarget => _kind == StarKind.Target;
    }
}
