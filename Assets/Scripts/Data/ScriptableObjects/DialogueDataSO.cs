using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Data
{
    [CreateAssetMenu(fileName = "NewDialogue", menuName = "RPG/Data/Dialogue")]
    public class DialogueDataSO : BaseDataSO
    {
        [Header("Dialogue Basic Info")]
        [SerializeField]
        private string npcId;
        public string NPCId => npcId;

        [SerializeField]
        private string chapterId;
        public string ChapterId => chapterId;

        [Header("Conditions")]
        [SerializeField]
        private ConditionDataSO[] unlockConditions;
        public ConditionDataSO[] UnlockConditions => unlockConditions;

        [Header("Flags")]
        [SerializeField]
        private bool isRepeatable;
        public bool IsRepeatable => isRepeatable;

        [SerializeField]
        private bool isCutscene;
        public bool IsCutscene => isCutscene;

        [Header("Nodes")]
        [SerializeField]
        private DialogueNodeDataSO[] nodes;
        public DialogueNodeDataSO[] Nodes => nodes;

        public DialogueData ToData()
        {
            var dialogueData = new DialogueData
            {
                dialogueId = id,
                npcId = npcId,
                chapterId = chapterId,
                unlockConditions = new List<ConditionData>(),
                isRepeatable = isRepeatable,
                isCutscene = isCutscene,
                nodes = new List<DialogueNodeData>()
            };

            foreach (var cond in unlockConditions)
            {
                if (cond != null)
                    dialogueData.unlockConditions.Add(cond.ToData());
            }

            foreach (var node in nodes)
            {
                if (node != null)
                    dialogueData.nodes.Add(node.ToData());
            }

            return dialogueData;
        }
    }

    [System.Serializable]
    public class DialogueNodeDataSO
    {
        [SerializeField]
        private string nodeId;
        public string NodeId => nodeId;

        [SerializeField]
        private DialogueNodeType nodeType;
        public DialogueNodeType NodeType => nodeType;

        [Header("Text Node")]
        [SerializeField]
        private string speakerId;
        public string SpeakerId => speakerId;

        [SerializeField]
        private string speakerName;
        public string SpeakerName => speakerName;

        [SerializeField]
        private string portraitId;
        public string PortraitId => portraitId;

        [SerializeField]
        private string textKey;
        public string TextKey => textKey;

        [SerializeField]
        [TextArea]
        private string textContent;
        public string TextContent => textContent;

        [SerializeField]
        private string nextNodeId;
        public string NextNodeId => nextNodeId;

        [Header("Choice Node")]
        [SerializeField]
        private ChoiceOptionDataSO[] choices;
        public ChoiceOptionDataSO[] Choices => choices;

        [Header("Condition Node")]
        [SerializeField]
        private ConditionDataSO[] conditions;
        public ConditionDataSO[] Conditions => conditions;

        [SerializeField]
        private string trueNodeId;
        public string TrueNodeId => trueNodeId;

        [SerializeField]
        private string falseNodeId;
        public string FalseNodeId => falseNodeId;

        [Header("Action Node")]
        [SerializeField]
        private ActionDataSO[] actions;
        public ActionDataSO[] Actions => actions;

        [Header("Task Node")]
        [SerializeField]
        private string targetTaskId;
        public string TargetTaskId => targetTaskId;

        public DialogueNodeData ToData()
        {
            var nodeData = new DialogueNodeData
            {
                nodeId = nodeId,
                nodeType = nodeType,
                speakerId = speakerId,
                speakerName = speakerName,
                portraitId = portraitId,
                textKey = textKey,
                textContent = textContent,
                nextNodeId = nextNodeId,
                trueNodeId = trueNodeId,
                falseNodeId = falseNodeId,
                targetTaskId = targetTaskId,
                choices = new List<ChoiceOptionData>(),
                conditions = new List<ConditionData>(),
                actions = new List<ActionData>()
            };

            foreach (var choice in choices)
            {
                if (choice != null)
                    nodeData.choices.Add(choice.ToData());
            }

            foreach (var cond in conditions)
            {
                if (cond != null)
                    nodeData.conditions.Add(cond.ToData());
            }

            foreach (var action in actions)
            {
                if (action != null)
                    nodeData.actions.Add(action.ToData());
            }

            return nodeData;
        }
    }

    [System.Serializable]
    public class ChoiceOptionDataSO
    {
        [SerializeField]
        private string choiceId;
        public string ChoiceId => choiceId;

        [SerializeField]
        private string textKey;
        public string TextKey => textKey;

        [SerializeField]
        [TextArea]
        private string textContent;
        public string TextContent => textContent;

        [SerializeField]
        private ConditionDataSO[] displayConditions;
        public ConditionDataSO[] DisplayConditions => displayConditions;

        [SerializeField]
        private ActionDataSO[] selectActions;
        public ActionDataSO[] SelectActions => selectActions;

        [SerializeField]
        private string nextNodeId;
        public string NextNodeId => nextNodeId;

        [SerializeField]
        private bool isLocked;
        public bool IsLocked => isLocked;

        [SerializeField]
        private string lockedReasonKey;
        public string LockedReasonKey => lockedReasonKey;

        public ChoiceOptionData ToData()
        {
            var optionData = new ChoiceOptionData
            {
                choiceId = choiceId,
                textKey = textKey,
                textContent = textContent,
                nextNodeId = nextNodeId,
                isLocked = isLocked,
                lockedReasonKey = lockedReasonKey,
                displayConditions = new List<ConditionData>(),
                selectActions = new List<ActionData>()
            };

            foreach (var cond in displayConditions)
            {
                if (cond != null)
                    optionData.displayConditions.Add(cond.ToData());
            }

            foreach (var action in selectActions)
            {
                if (action != null)
                    optionData.selectActions.Add(action.ToData());
            }

            return optionData;
        }
    }

    [System.Serializable]
    public class ConditionDataSO
    {
        [SerializeField]
        private ConditionType conditionType;
        public ConditionType ConditionType => conditionType;

        [SerializeField]
        private string targetId;
        public string TargetId => targetId;

        [SerializeField]
        private int intValue;
        public int IntValue => intValue;

        [SerializeField]
        private string stringValue;
        public string StringValue => stringValue;

        [SerializeField]
        private bool boolValue;
        public bool BoolValue => boolValue;

        [SerializeField]
        private bool invertCondition;
        public bool InvertCondition => invertCondition;

        [SerializeField]
        private string customLogicId;
        public string CustomLogicId => customLogicId;

        public ConditionData ToData()
        {
            return new ConditionData
            {
                conditionType = conditionType,
                targetId = targetId,
                intValue = intValue,
                stringValue = stringValue,
                boolValue = boolValue,
                invertCondition = invertCondition,
                customLogicId = customLogicId
            };
        }
    }

    [System.Serializable]
    public class ActionDataSO
    {
        [SerializeField]
        private ActionType actionType;
        public ActionType ActionType => actionType;

        [SerializeField]
        private string targetId;
        public string TargetId => targetId;

        [SerializeField]
        private int intValue;
        public int IntValue => intValue;

        [SerializeField]
        private string stringValue;
        public string StringValue => stringValue;

        [SerializeField]
        private bool boolValue;
        public bool BoolValue => boolValue;

        [SerializeField]
        private float floatValue;
        public float FloatValue => floatValue;

        [SerializeField]
        private string customLogicId;
        public string CustomLogicId => customLogicId;

        public ActionData ToData()
        {
            return new ActionData
            {
                actionType = actionType,
                targetId = targetId,
                intValue = intValue,
                stringValue = stringValue,
                boolValue = boolValue,
                floatValue = floatValue,
                customLogicId = customLogicId
            };
        }
    }
}
