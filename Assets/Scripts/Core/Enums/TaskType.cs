namespace RPG.Core
{
    public enum TaskType
    {
        Main,
        Side,
        Hidden
    }

    public enum TaskStatus
    {
        Locked,
        Available,
        InProgress,
        Completed,
        Failed
    }

    public enum TaskObjectiveType
    {
        TalkToNPC,
        CollectItem,
        FindClue,
        ReachLocation,
        MakeChoice,
        KillEnemy,
        Custom
    }
}
