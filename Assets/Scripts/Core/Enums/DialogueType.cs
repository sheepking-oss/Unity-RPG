namespace RPG.Core
{
    public enum DialogueNodeType
    {
        Start,
        Text,
        Choice,
        Condition,
        Action,
        End
    }

    public enum ConditionType
    {
        TaskStatus,
        HasItem,
        HasClue,
        NPCFavorability,
        FactionReputation,
        ChapterProgress,
        ChoiceMade,
        Custom
    }

    public enum ActionType
    {
        StartTask,
        CompleteTask,
        UpdateTaskProgress,
        AddItem,
        RemoveItem,
        AddClue,
        RemoveClue,
        ModifyFavorability,
        ModifyReputation,
        AdvanceChapter,
        TriggerCutscene,
        ChangeScene,
        RecordChoice,
        UnlockEnding,
        Custom
    }

    public enum FavorabilityLevel
    {
        Enemy,
        Dislike,
        Neutral,
        Friendly,
        Trusted,
        Loved
    }

    public enum ReputationLevel
    {
        Hated,
        Hostile,
        Unfriendly,
        Neutral,
        Friendly,
        Honored,
        Revered
    }
}
