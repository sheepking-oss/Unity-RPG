using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class ConditionGroupData
    {
        public string groupId;
        public string groupName;
        public ConditionLogicType logicType;
        public List<ConditionData> conditions;
        public List<ConditionGroupData> subGroups;
        public bool invertResult;

        public ConditionGroupData()
        {
            logicType = ConditionLogicType.AllTrue;
            conditions = new List<ConditionData>();
            subGroups = new List<ConditionGroupData>();
            invertResult = false;
        }
    }

    [Serializable]
    public class TaskProgressCondition : ConditionData
    {
        public TaskObjectiveType objectiveType;
        public string objectiveId;
        public ComparisonOperator objectiveComparison;
        public int targetProgress;
    }

    [Serializable]
    public class DialogueHistoryCondition : ConditionData
    {
        public string dialogueId;
        public string nodeId;
        public string choiceId;
        public bool requireCompleted;
        public bool requireViewed;
    }

    [Serializable]
    public class TimingCondition : ConditionData
    {
        public string relatedTaskId;
        public ComparisonOperator timeComparison;
        public float secondsSinceStart;
        public float secondsSinceComplete;
    }
}
