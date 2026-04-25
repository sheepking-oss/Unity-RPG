using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Managers
{
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        public event System.Action<DialogueData> OnDialogueStarted;
        public event System.Action<DialogueNodeData> OnNodeDisplayed;
        public event System.Action<List<ChoiceOptionData>> OnChoicesDisplayed;
        public event System.Action<DialogueData> OnDialogueEnded;

        public DialogueData CurrentDialogue { get; private set; }
        public DialogueNodeData CurrentNode { get; private set; }

        private Dictionary<string, DialogueNodeData> nodeLookup;

        public bool IsInDialogue { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public bool StartDialogue(string dialogueId)
        {
            if (IsInDialogue)
            {
                Debug.LogWarning("[DialogueManager] Cannot start dialogue: already in dialogue.");
                return false;
            }

            var dialogueData = DataManager.Instance?.GetDialogueData(dialogueId);
            if (dialogueData == null)
            {
                Debug.LogError($"[DialogueManager] Dialogue not found: {dialogueId}");
                return false;
            }

            if (!StateManager.Instance.EvaluateAllConditions(dialogueData.unlockConditions))
            {
                Debug.LogWarning($"[DialogueManager] Dialogue conditions not met: {dialogueId}");
                return false;
            }

            CurrentDialogue = dialogueData;
            IsInDialogue = true;

            BuildNodeLookup();

            var startNode = FindStartNode();
            if (startNode == null)
            {
                Debug.LogError($"[DialogueManager] No start node found in dialogue: {dialogueId}");
                EndDialogue();
                return false;
            }

            OnDialogueStarted?.Invoke(CurrentDialogue);
            ProcessNode(startNode);

            return true;
        }

        public bool StartDialogueWithNPC(string npcId)
        {
            if (SaveManager.Instance == null || !SaveManager.Instance.HasActiveSave)
                return false;

            var gameState = SaveManager.Instance.CurrentGameState;
            if (!gameState.npcStates.TryGetValue(npcId, out var npcState))
                return false;

            var availableDialogues = GetAvailableDialoguesForNPC(npcId);
            if (availableDialogues.Count == 0)
            {
                Debug.Log($"[DialogueManager] No available dialogues for NPC: {npcId}");
                return false;
            }

            return StartDialogue(availableDialogues[0].dialogueId);
        }

        public List<DialogueData> GetAvailableDialoguesForNPC(string npcId)
        {
            var list = new List<DialogueData>();
            var allDialogues = DataManager.Instance?.GetDialoguesByNPC(npcId);

            if (allDialogues == null)
                return list;

            foreach (var dialogue in allDialogues)
            {
                if (StateManager.Instance.EvaluateAllConditions(dialogue.unlockConditions))
                {
                    list.Add(dialogue);
                }
            }

            return list;
        }

        private void BuildNodeLookup()
        {
            nodeLookup = new Dictionary<string, DialogueNodeData>();
            foreach (var node in CurrentDialogue.nodes)
            {
                nodeLookup[node.nodeId] = node;
            }
        }

        private DialogueNodeData FindStartNode()
        {
            foreach (var node in CurrentDialogue.nodes)
            {
                if (node.nodeType == DialogueNodeType.Start)
                    return node;
            }

            if (CurrentDialogue.nodes.Count > 0)
                return CurrentDialogue.nodes[0];

            return null;
        }

        private void ProcessNode(DialogueNodeData node)
        {
            CurrentNode = node;

            switch (node.nodeType)
            {
                case DialogueNodeType.Start:
                    ProcessStartNode(node);
                    break;

                case DialogueNodeType.Text:
                    ProcessTextNode(node);
                    break;

                case DialogueNodeType.Choice:
                    ProcessChoiceNode(node);
                    break;

                case DialogueNodeType.Condition:
                    ProcessConditionNode(node);
                    break;

                case DialogueNodeType.Action:
                    ProcessActionNode(node);
                    break;

                case DialogueNodeType.End:
                    ProcessEndNode(node);
                    break;

                default:
                    MoveToNextNode(node.nextNodeId);
                    break;
            }
        }

        private void ProcessStartNode(DialogueNodeData node)
        {
            if (!string.IsNullOrEmpty(node.nextNodeId))
            {
                MoveToNextNode(node.nextNodeId);
            }
        }

        private void ProcessTextNode(DialogueNodeData node)
        {
            OnNodeDisplayed?.Invoke(node);
        }

        private void ProcessChoiceNode(DialogueNodeData node)
        {
            var availableChoices = new List<ChoiceOptionData>();

            foreach (var choice in node.choices)
            {
                if (StateManager.Instance.EvaluateAllConditions(choice.displayConditions))
                {
                    availableChoices.Add(choice);
                }
            }

            OnChoicesDisplayed?.Invoke(availableChoices);
        }

        private void ProcessConditionNode(DialogueNodeData node)
        {
            bool allConditionsMet = StateManager.Instance.EvaluateAllConditions(node.conditions);

            string nextNodeId = allConditionsMet ? node.trueNodeId : node.falseNodeId;
            MoveToNextNode(nextNodeId);
        }

        private void ProcessActionNode(DialogueNodeData node)
        {
            ActionExecutor.Instance?.ExecuteActions(node.actions);
            MoveToNextNode(node.nextNodeId);
        }

        private void ProcessEndNode(DialogueNodeData node)
        {
            if (node.actions != null && node.actions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(node.actions);
            }

            EndDialogue();
        }

        public void SelectChoice(string choiceId)
        {
            if (CurrentNode == null || CurrentNode.nodeType != DialogueNodeType.Choice)
                return;

            foreach (var choice in CurrentNode.choices)
            {
                if (choice.choiceId == choiceId)
                {
                    if (choice.isLocked && !StateManager.Instance.EvaluateAllConditions(choice.displayConditions))
                    {
                        Debug.LogWarning($"[DialogueManager] Choice is locked: {choiceId}");
                        return;
                    }

                    if (!string.IsNullOrEmpty(choice.choiceId))
                    {
                        StateManager.Instance?.RecordChoice(choice.choiceId);
                    }

                    if (choice.selectActions != null && choice.selectActions.Count > 0)
                    {
                        ActionExecutor.Instance?.ExecuteActions(choice.selectActions);
                    }

                    MoveToNextNode(choice.nextNodeId);
                    return;
                }
            }

            Debug.LogError($"[DialogueManager] Choice not found: {choiceId}");
        }

        public void ContinueDialogue()
        {
            if (CurrentNode == null)
                return;

            if (CurrentNode.nodeType == DialogueNodeType.Text || CurrentNode.nodeType == DialogueNodeType.Start)
            {
                if (!string.IsNullOrEmpty(CurrentNode.nextNodeId))
                {
                    MoveToNextNode(CurrentNode.nextNodeId);
                }
                else
                {
                    EndDialogue();
                }
            }
        }

        private void MoveToNextNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                EndDialogue();
                return;
            }

            if (nodeLookup.TryGetValue(nodeId, out var nextNode))
            {
                ProcessNode(nextNode);
            }
            else
            {
                Debug.LogError($"[DialogueManager] Node not found: {nodeId}");
                EndDialogue();
            }
        }

        private void EndDialogue()
        {
            if (CurrentDialogue != null)
            {
                if (SaveManager.Instance != null && SaveManager.Instance.HasActiveSave)
                {
                    var gameState = SaveManager.Instance.CurrentGameState;
                    var npcId = CurrentDialogue.npcId;

                    if (!string.IsNullOrEmpty(npcId))
                    {
                        if (gameState.npcStates.TryGetValue(npcId, out var npcState))
                        {
                            if (!npcState.completedDialogueIds.Contains(CurrentDialogue.dialogueId))
                            {
                                npcState.completedDialogueIds.Add(CurrentDialogue.dialogueId);
                            }

                            if (!CurrentDialogue.isRepeatable)
                            {
                                npcState.availableDialogueIds.Remove(CurrentDialogue.dialogueId);
                            }
                        }
                    }
                }

                OnDialogueEnded?.Invoke(CurrentDialogue);
            }

            CurrentDialogue = null;
            CurrentNode = null;
            IsInDialogue = false;
            nodeLookup = null;
        }

        public void ForceEndDialogue()
        {
            EndDialogue();
        }
    }
}
