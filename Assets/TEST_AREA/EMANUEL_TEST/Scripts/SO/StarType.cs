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
        [SerializeField] private StarKind kind;
        [SerializeField] private string displayName;
        [SerializeField] private int maxInputs;
        [SerializeField] private int maxOutputs;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private Sprite sprite;

        public StarKind Kind => kind;
        public string DisplayName => displayName;
        public int MaxInputs => maxInputs;
        public int MaxOutputs => maxOutputs;
        public Color Color => color;
        public Sprite Sprite => sprite;
        public bool IsSource => kind == StarKind.Source;
        public bool IsTarget => kind == StarKind.Target;
    }
}
