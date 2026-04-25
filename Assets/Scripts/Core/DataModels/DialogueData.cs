using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class DialogueData
    {
        public string dialogueId;
        public string npcId;
        public string chapterId;
        public List<ConditionData> unlockConditions;
        public bool isRepeatable;
        public bool isCutscene;
        public List<DialogueNodeData> nodes;
    }

    [Serializable]
    public class DialogueNodeData
    {
        public string nodeId;
        public DialogueNodeType nodeType;
        public string speakerId;
        public string speakerName;
        public string portraitId;
        public string textKey;
        public string textContent;
        public List<ChoiceOptionData> choices;
        public List<ConditionData> conditions;
        public string trueNodeId;
        public string falseNodeId;
        public List<ActionData> actions;
        public string nextNodeId;
        public string targetTaskId;
    }

    [Serializable]
    public class ChoiceOptionData
    {
        public string choiceId;
        public string textKey;
        public string textContent;
        public List<ConditionData> displayConditions;
        public List<ActionData> selectActions;
        public string nextNodeId;
        public bool isLocked;
        public string lockedReasonKey;
    }
}
