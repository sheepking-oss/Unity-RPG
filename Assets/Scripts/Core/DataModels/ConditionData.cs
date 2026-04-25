using System;

namespace RPG.Core
{
    [Serializable]
    public class ConditionData
    {
        public ConditionType conditionType;
        public string targetId;
        public int intValue;
        public string stringValue;
        public bool boolValue;
        public bool invertCondition;
        public string customLogicId;
    }

    [Serializable]
    public class ActionData
    {
        public ActionType actionType;
        public string targetId;
        public int intValue;
        public string stringValue;
        public bool boolValue;
        public float floatValue;
        public string customLogicId;
    }
}
