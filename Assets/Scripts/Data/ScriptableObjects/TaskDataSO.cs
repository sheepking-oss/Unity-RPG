using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Data
{
    [CreateAssetMenu(fileName = "NewTask", menuName = "RPG/Data/Task")]
    public class TaskDataSO : BaseDataSO
    {
        [Header("Task Basic Info")]
        [SerializeField]
        private string taskNameKey;
        public string TaskNameKey => taskNameKey;

        [SerializeField]
        [TextArea]
        private string taskDescriptionKey;
        public string TaskDescriptionKey => taskDescriptionKey;

        [SerializeField]
        private TaskType taskType;
        public TaskType TaskType => taskType;

        [Header("Chapter and Prerequisites")]
        [SerializeField]
        private string chapterId;
        public string ChapterId => chapterId;

        [SerializeField]
        private string parentTaskId;
        public string ParentTaskId => parentTaskId;

        [SerializeField]
        private string[] prerequisiteTaskIds;
        public string[] PrerequisiteTaskIds => prerequisiteTaskIds;

        [SerializeField]
        private ConditionDataSO[] unlockConditions;
        public ConditionDataSO[] UnlockConditions => unlockConditions;

        [Header("Objectives")]
        [SerializeField]
        private TaskObjectiveDataSO[] objectives;
        public TaskObjectiveDataSO[] Objectives => objectives;

        [Header("Rewards")]
        [SerializeField]
        private TaskRewardDataSO[] rewards;
        public TaskRewardDataSO[] Rewards => rewards;

        [Header("Actions")]
        [SerializeField]
        private ActionDataSO[] onStartActions;
        public ActionDataSO[] OnStartActions => onStartActions;

        [SerializeField]
        private ActionDataSO[] onCompleteActions;
        public ActionDataSO[] OnCompleteActions => onCompleteActions;

        [SerializeField]
        private ActionDataSO[] onFailActions;
        public ActionDataSO[] OnFailActions => onFailActions;

        [Header("Flags")]
        [SerializeField]
        private bool isRepeatable;
        public bool IsRepeatable => isRepeatable;

        [SerializeField]
        private int priority = 0;
        public int Priority => priority;

        public TaskData ToData()
        {
            var taskData = new TaskData
            {
                taskId = id,
                taskNameKey = taskNameKey,
                taskDescriptionKey = taskDescriptionKey,
                taskType = taskType,
                chapterId = chapterId,
                parentTaskId = parentTaskId,
                prerequisiteTaskIds = new List<string>(prerequisiteTaskIds),
                unlockConditions = new List<ConditionData>(),
                objectives = new TaskObjectiveData[objectives.Length],
                rewards = new TaskRewardData[rewards.Length],
                onStartActions = new List<ActionData>(),
                onCompleteActions = new List<ActionData>(),
                onFailActions = new List<ActionData>(),
                isRepeatable = isRepeatable,
                priority = priority
            };

            foreach (var cond in unlockConditions)
            {
                if (cond != null)
                    taskData.unlockConditions.Add(cond.ToData());
            }

            for (int i = 0; i < objectives.Length; i++)
            {
                if (objectives[i] != null)
                    taskData.objectives[i] = objectives[i].ToData();
            }

            for (int i = 0; i < rewards.Length; i++)
            {
                if (rewards[i] != null)
                    taskData.rewards[i] = rewards[i].ToData();
            }

            foreach (var action in onStartActions)
            {
                if (action != null)
                    taskData.onStartActions.Add(action.ToData());
            }

            foreach (var action in onCompleteActions)
            {
                if (action != null)
                    taskData.onCompleteActions.Add(action.ToData());
            }

            foreach (var action in onFailActions)
            {
                if (action != null)
                    taskData.onFailActions.Add(action.ToData());
            }

            return taskData;
        }
    }

    [System.Serializable]
    public class TaskObjectiveDataSO
    {
        [SerializeField]
        private string objectiveId;
        public string ObjectiveId => objectiveId;

        [SerializeField]
        private TaskObjectiveType objectiveType;
        public TaskObjectiveType ObjectiveType => objectiveType;

        [SerializeField]
        private string descriptionKey;
        public string DescriptionKey => descriptionKey;

        [SerializeField]
        private string targetId;
        public string TargetId => targetId;

        [SerializeField]
        private int targetCount = 1;
        public int TargetCount => targetCount;

        [SerializeField]
        private ConditionDataSO[] completionConditions;
        public ConditionDataSO[] CompletionConditions => completionConditions;

        [SerializeField]
        private bool isOptional;
        public bool IsOptional => isOptional;

        [SerializeField]
        private bool isHidden;
        public bool IsHidden => isHidden;

        public TaskObjectiveData ToData()
        {
            var data = new TaskObjectiveData
            {
                objectiveId = objectiveId,
                objectiveType = objectiveType,
                descriptionKey = descriptionKey,
                targetId = targetId,
                targetCount = targetCount,
                currentCount = 0,
                completionConditions = new List<ConditionData>(),
                isOptional = isOptional,
                isHidden = isHidden
            };

            foreach (var cond in completionConditions)
            {
                if (cond != null)
                    data.completionConditions.Add(cond.ToData());
            }

            return data;
        }
    }

    [System.Serializable]
    public class TaskRewardDataSO
    {
        [SerializeField]
        private RewardType rewardType;
        public RewardType RewardType => rewardType;

        [SerializeField]
        private string itemId;
        public string ItemId => itemId;

        [SerializeField]
        private string npcId;
        public string NPCId => npcId;

        [SerializeField]
        private string factionId;
        public string FactionId => factionId;

        [SerializeField]
        private int amount;
        public int Amount => amount;

        [SerializeField]
        private string customRewardId;
        public string CustomRewardId => customRewardId;

        public TaskRewardData ToData()
        {
            return new TaskRewardData
            {
                rewardType = rewardType,
                itemId = itemId,
                npcId = npcId,
                factionId = factionId,
                amount = amount,
                customRewardId = customRewardId
            };
        }
    }
}
