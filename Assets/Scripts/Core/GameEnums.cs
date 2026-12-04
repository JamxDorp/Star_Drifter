namespace StarDrifter.Core
{
    public enum StarType
    {
        Source = 0,
        Simple = 1,
        Dual = 2,
        Contrary = 3,
        Eclipse = 4,
        Pulsar = 5,
        Target = 6
    }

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

    public static class GameSceneNames
    {
        public const string MainMenu = "Scene_MainMenu";
        public const string LevelMap = "Scene_LevelMap";
        public const string Level = "Scene_Level";
        public const string Final = "Scene_Final";
    }
}
