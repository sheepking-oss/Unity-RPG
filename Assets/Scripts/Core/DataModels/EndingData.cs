using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class EndingData
    {
        public string endingId;
        public string endingNameKey;
        public string endingDescriptionKey;
        public EndingType endingType;
        public List<ConditionData> unlockConditions;
        public List<ActionData> onTriggerActions;
        public string cutsceneId;
        public string sceneName;
        public int priority;
        public bool isSecret;
        public bool isTrueEnding;
    }

    public enum EndingType
    {
        Good,
        Neutral,
        Bad,
        Secret,
        True
    }
}
