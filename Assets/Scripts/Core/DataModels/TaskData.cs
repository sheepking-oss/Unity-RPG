using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class TaskData
    {
        public string taskId;
        public string taskNameKey;
        public string taskDescriptionKey;
        public TaskType taskType;
        public string chapterId;
        public string parentTaskId;
        public List<string> prerequisiteTaskIds;
        public List<ConditionData> unlockConditions;
        public TaskObjectiveData[] objectives;
        public TaskRewardData[] rewards;
        public List<ActionData> onStartActions;
        public List<ActionData> onCompleteActions;
        public List<ActionData> onFailActions;
        public bool isRepeatable;
        public int priority;
    }

    [Serializable]
    public class TaskObjectiveData
    {
        public string objectiveId;
        public TaskObjectiveType objectiveType;
        public string descriptionKey;
        public string targetId;
        public int targetCount;
        public int currentCount;
        public List<ConditionData> completionConditions;
        public bool isOptional;
        public bool isHidden;
    }

    [Serializable]
    public class TaskRewardData
    {
        public RewardType rewardType;
        public string itemId;
        public string npcId;
        public string factionId;
        public int amount;
        public string customRewardId;
    }

    public enum RewardType
    {
        Item,
        Favorability,
        Reputation,
        Experience,
        Custom
    }
}
