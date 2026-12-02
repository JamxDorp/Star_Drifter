namespace StarDrifter.Core
{
    /// <summary>
    /// All star archetypes defined in the Star Drifter GDD.
    /// </summary>
    public enum StarType
    {
        Source = 0,
        Simple = 1,   // OR (2 inputs)
        Dual = 2,     // AND (2 inputs)
        Contrary = 3, // XOR (2 inputs)
        Eclipse = 4,  // NOT (1 input)
        Pulsar = 5,   // Memory latch (1 input)
        Target = 6    // Level goal (1 input)
    }

    /// <summary>
    /// Reasons a player's attempted link can be rejected.
    /// </summary>
    public enum LinkRejectionReason
    {
        None = 0,
        SameStar = 1,
        NotUpward = 2,
        Duplicate = 3,
        SourceCannotReceiveInput = 4,
        TargetInputLimitReached = 5,
        TooFar = 6,
        CrossingExistingLink = 7,
        PassesThroughStar = 8,
        LineBudgetReached = 9
    }

    /// <summary>
    /// Canonical Unity scene names matching Assets/Scenes/.
    /// </summary>
    public static class GameSceneNames
    {
        public const string MainMenu = "Scene_MainMenu";
        public const string LevelMap = "Scene_LevelMap";
        public const string Level = "Scene_Level";
        public const string Final = "Scene_Final";
    }
}
