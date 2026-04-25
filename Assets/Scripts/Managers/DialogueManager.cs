using UnityEngine;
using RPG.Core;
using System.Collections.Generic;
using System.Text;

namespace RPG.Managers
{
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        public event System.Action<DialogueData> OnDialogueStarted;
        public event System.Action<DialogueNodeData> OnNodeDisplayed;
        public event System.Action<List<ChoiceOptionData>> OnChoicesDisplayed;
        public event System.Action<DialogueData> OnDialogueEnded;

        [Header("Dialogue Priority Settings")]
        [SerializeField]
        private int mainStoryPriority = 1000;
        [SerializeField]
        private int sideQuestPriority = 500;
        [SerializeField]
        private int repeatablePriority = 100;

        [Header("Debug Settings")]
        [SerializeField]
        private bool enableDialogueLogging = true;
        [SerializeField]
        private bool enableDetailedLogging = false;

        public DialogueData CurrentDialogue { get; private set; }
        public DialogueNodeData CurrentNode { get; private set; }

        private Dictionary<string, DialogueNodeData> nodeLookup;
        private List<string> _selectedChoicesInCurrentDialogue;

        public bool IsInDialogue { get; private set; }

        private StringBuilder _logBuilder = new StringBuilder();
        private const string LOG_PREFIX = "[DialogueManager]";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _selectedChoicesInCurrentDialogue = new List<string>();
        }

        public bool StartDialogue(string dialogueId)
        {
            if (IsInDialogue)
            {
                LogWarning($"Cannot start dialogue '{dialogueId}': already in dialogue '{CurrentDialogue?.dialogueId ?? "null"}'");
                return false;
            }

            var dialogueData = DataManager.Instance?.GetDialogueData(dialogueId);
            if (dialogueData == null)
            {
                LogError($"Dialogue not found: {dialogueId}");
                return false;
            }

            if (!StateManager.Instance.EvaluateAllConditions(dialogueData.unlockConditions))
            {
                LogWarning($"Dialogue '{dialogueId}' unlock conditions not met");
                return false;
            }

            if (enableDialogueLogging)
            {
                LogDebug($"Starting dialogue: '{dialogueId}' (NPC: {dialogueData.npcId}, Repeatable: {dialogueData.isRepeatable})");
            }

            CurrentDialogue = dialogueData;
            IsInDialogue = true;
            _selectedChoicesInCurrentDialogue.Clear();

            BuildNodeLookup();

            var startNode = FindStartNode();
            if (startNode == null)
            {
                LogError($"No start node found in dialogue: {dialogueId}");
                EndDialogue();
                return false;
            }

            UpdateDialogueHistory(dialogueId, false);

            OnDialogueStarted?.Invoke(CurrentDialogue);
            ProcessNode(startNode);

            return true;
        }

        public bool StartDialogueWithNPC(string npcId)
        {
            if (SaveManager.Instance == null || !SaveManager.Instance.HasActiveSave)
            {
                LogWarning("Cannot start dialogue: no active game state");
                return false;
            }

            var availableDialogues = GetAvailableDialoguesForNPC(npcId);
            if (availableDialogues.Count == 0)
            {
                if (enableDetailedLogging)
                {
                    LogDebug($"No available dialogues for NPC: {npcId}");
                }
                return false;
            }

            SortDialoguesByPriority(availableDialogues);

            if (enableDialogueLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Available dialogues for NPC '{npcId}':");
                for (int i = 0; i < availableDialogues.Count; i++)
                {
                    _logBuilder.AppendLine($"  [{i + 1}] '{availableDialogues[i].dialogueId}' (priority: {CalculateDialoguePriority(availableDialogues[i])})");
                }
                LogDebug(_logBuilder.ToString());
            }

            return StartDialogue(availableDialogues[0].dialogueId);
        }

        public List<DialogueData> GetAvailableDialoguesForNPC(string npcId)
        {
            var list = new List<DialogueData>();
            var allDialogues = DataManager.Instance?.GetDialoguesByNPC(npcId);

            if (allDialogues == null)
            {
                LogWarning($"No dialogues found for NPC: {npcId}");
                return list;
            }

            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
            {
                LogWarning("Cannot get available dialogues: no active game state");
                return list;
            }

            var npcState = gameState.npcStates.ContainsKey(npcId) ? gameState.npcStates[npcId] : null;

            foreach (var dialogue in allDialogues)
            {
                bool isAvailable = true;

                if (npcState != null && npcState.completedDialogueIds.Contains(dialogue.dialogueId))
                {
                    if (!dialogue.isRepeatable)
                    {
                        if (enableDetailedLogging)
                        {
                            LogDebug($"Dialogue '{dialogue.dialogueId}' is non-repeatable and already completed, skipping");
                        }
                        isAvailable = false;
                    }
                }

                if (isAvailable && !StateManager.Instance.EvaluateAllConditions(dialogue.unlockConditions))
                {
                    if (enableDetailedLogging)
                    {
                        LogDebug($"Dialogue '{dialogue.dialogueId}' conditions not met, skipping");
                    }
                    isAvailable = false;
                }

                if (isAvailable)
                {
                    list.Add(dialogue);
                }
            }

            return list;
        }

        private void SortDialoguesByPriority(List<DialogueData> dialogues)
        {
            dialogues.Sort((a, b) =>
            {
                int priorityA = CalculateDialoguePriority(a);
                int priorityB = CalculateDialoguePriority(b);

                if (priorityB != priorityA)
                {
                    return priorityB.CompareTo(priorityA);
                }

                bool aViewed = HasDialogueBeenViewed(a.dialogueId);
                bool bViewed = HasDialogueBeenViewed(b.dialogueId);

                if (aViewed != bViewed)
                {
                    return aViewed ? 1 : -1;
                }

                int viewCountA = GetDialogueViewCount(a.dialogueId);
                int viewCountB = GetDialogueViewCount(b.dialogueId);

                return viewCountA.CompareTo(viewCountB);
            });
        }

        private int CalculateDialoguePriority(DialogueData dialogue)
        {
            int priority = 0;

            var relatedTasks = GetDialogueRelatedTasks(dialogue.dialogueId);
            foreach (var taskId in relatedTasks)
            {
                var taskData = DataManager.Instance?.GetTaskData(taskId);
                if (taskData != null)
                {
                    switch (taskData.taskType)
                    {
                        case TaskType.Main:
                            priority = Mathf.Max(priority, mainStoryPriority);
                            break;
                        case TaskType.Side:
                            priority = Mathf.Max(priority, sideQuestPriority);
                            break;
                        case TaskType.Hidden:
                            priority = Mathf.Max(priority, sideQuestPriority + 50);
                            break;
                    }
                    priority += taskData.priority;
                }
            }

            if (dialogue.isCutscene)
            {
                priority += 200;
            }

            if (dialogue.isRepeatable)
            {
                priority = Mathf.Min(priority, repeatablePriority);
            }

            return priority;
        }

        private List<string> GetDialogueRelatedTasks(string dialogueId)
        {
            var list = new List<string>();
            var allTasks = DataManager.Instance?.GetAllTasks();

            if (allTasks == null)
                return list;

            foreach (var task in allTasks)
            {
                if (task.onStartActions != null)
                {
                    foreach (var action in task.onStartActions)
                    {
                        if (action.actionType == ActionType.StartTask && action.targetId == dialogueId)
                        {
                            list.Add(task.taskId);
                        }
                    }
                }

                if (task.onCompleteActions != null)
                {
                    foreach (var action in task.onCompleteActions)
                    {
                        if (action.actionType == ActionType.StartTask && action.targetId == dialogueId)
                        {
                            list.Add(task.taskId);
                        }
                    }
                }
            }

            return list;
        }

        private void BuildNodeLookup()
        {
            nodeLookup = new Dictionary<string, DialogueNodeData>();
            foreach (var node in CurrentDialogue.nodes)
            {
                if (nodeLookup.ContainsKey(node.nodeId))
                {
                    LogWarning($"Duplicate node ID found in dialogue: {node.nodeId}");
                }
                else
                {
                    nodeLookup[node.nodeId] = node;
                }
            }

            if (enableDetailedLogging)
            {
                LogDebug($"Node lookup built with {nodeLookup.Count} nodes");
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
            {
                LogWarning($"No Start node found in dialogue '{CurrentDialogue.dialogueId}', using first node");
                return CurrentDialogue.nodes[0];
            }

            return null;
        }

        private void ProcessNode(DialogueNodeData node)
        {
            CurrentNode = node;

            if (enableDetailedLogging)
            {
                LogDebug($"Processing node: '{node.nodeId}' (Type: {node.nodeType})");
            }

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
                    LogWarning($"Unknown node type: {node.nodeType}, moving to next node");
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
            else
            {
                LogError($"Start node '{node.nodeId}' has no nextNodeId");
                EndDialogue();
            }
        }

        private void ProcessTextNode(DialogueNodeData node)
        {
            OnNodeDisplayed?.Invoke(node);
        }

        private void ProcessChoiceNode(DialogueNodeData node)
        {
            var availableChoices = new List<ChoiceOptionData>();

            if (enableDetailedLogging)
            {
                LogDebug($"Processing choice node '{node.nodeId}' with {node.choices?.Count ?? 0} choices");
            }

            if (node.choices == null || node.choices.Count == 0)
            {
                LogWarning($"Choice node '{node.nodeId}' has no choices, moving to next node");
                MoveToNextNode(node.nextNodeId);
                return;
            }

            for (int i = 0; i < node.choices.Count; i++)
            {
                var choice = node.choices[i];
                bool conditionsMet = StateManager.Instance.EvaluateAllConditions(choice.displayConditions);

                if (enableDetailedLogging)
                {
                    LogDebug($"  Choice [{i + 1}] '{choice.choiceId}': conditionsMet={conditionsMet}, isLocked={choice.isLocked}");
                }

                if (conditionsMet)
                {
                    availableChoices.Add(choice);
                }
                else if (!choice.isLocked)
                {
                    if (enableDetailedLogging)
                    {
                        LogDebug($"  Choice '{choice.choiceId}' conditions not met and not locked, skipping");
                    }
                }
            }

            if (availableChoices.Count == 0)
            {
                LogWarning($"No available choices in node '{node.nodeId}', checking for fallback nextNodeId");

                if (!string.IsNullOrEmpty(node.nextNodeId))
                {
                    MoveToNextNode(node.nextNodeId);
                }
                else
                {
                    LogError($"Choice node '{node.nodeId}' has no available choices and no fallback");
                    EndDialogue();
                }
                return;
            }

            OnChoicesDisplayed?.Invoke(availableChoices);
        }

        private void ProcessConditionNode(DialogueNodeData node)
        {
            if (enableDetailedLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Processing condition node '{node.nodeId}':");
                _logBuilder.AppendLine($"  TrueNode: {node.trueNodeId}");
                _logBuilder.AppendLine($"  FalseNode: {node.falseNodeId}");
                _logBuilder.AppendLine($"  Conditions count: {node.conditions?.Count ?? 0}");
                LogDebug(_logBuilder.ToString());
            }

            bool allConditionsMet = StateManager.Instance.EvaluateAllConditions(node.conditions);

            string nextNodeId = allConditionsMet ? node.trueNodeId : node.falseNodeId;

            if (enableDialogueLogging)
            {
                LogDebug($"Condition node '{node.nodeId}' result: {allConditionsMet} -> next: '{nextNodeId}'");
            }

            if (string.IsNullOrEmpty(nextNodeId))
            {
                LogError($"Condition node '{node.nodeId}' has empty {(allConditionsMet ? "true" : "false")}NodeId");
                EndDialogue();
                return;
            }

            MoveToNextNode(nextNodeId);
        }

        private void ProcessActionNode(DialogueNodeData node)
        {
            if (enableDetailedLogging)
            {
                LogDebug($"Processing action node '{node.nodeId}' with {node.actions?.Count ?? 0} actions");
            }

            if (node.actions != null && node.actions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(node.actions);
            }

            MoveToNextNode(node.nextNodeId);
        }

        private void ProcessEndNode(DialogueNodeData node)
        {
            if (enableDialogueLogging)
            {
                LogDebug($"Processing end node '{node.nodeId}'");
            }

            if (node.actions != null && node.actions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(node.actions);
            }

            EndDialogue();
        }

        public void SelectChoice(string choiceId)
        {
            if (CurrentNode == null || CurrentNode.nodeType != DialogueNodeType.Choice)
            {
                LogWarning($"Cannot select choice: not in a choice node (current: {CurrentNode?.nodeType})");
                return;
            }

            foreach (var choice in CurrentNode.choices)
            {
                if (choice.choiceId == choiceId)
                {
                    bool conditionsMet = StateManager.Instance.EvaluateAllConditions(choice.displayConditions);

                    if (choice.isLocked && !conditionsMet)
                    {
                        LogWarning($"Choice '{choiceId}' is locked and conditions not met");
                        return;
                    }

                    if (enableDialogueLogging)
                    {
                        LogDebug($"Selected choice: '{choiceId}' (nextNode: {choice.nextNodeId})");
                    }

                    if (!string.IsNullOrEmpty(choice.choiceId))
                    {
                        StateManager.Instance?.RecordChoice(choice.choiceId);
                        _selectedChoicesInCurrentDialogue.Add(choice.choiceId);
                    }

                    if (choice.selectActions != null && choice.selectActions.Count > 0)
                    {
                        ActionExecutor.Instance?.ExecuteActions(choice.selectActions);
                    }

                    MoveToNextNode(choice.nextNodeId);
                    return;
                }
            }

            LogError($"Choice not found: {choiceId}");
        }

        public void ContinueDialogue()
        {
            if (CurrentNode == null)
            {
                LogWarning("Cannot continue dialogue: no current node");
                return;
            }

            if (CurrentNode.nodeType == DialogueNodeType.Text || CurrentNode.nodeType == DialogueNodeType.Start)
            {
                if (!string.IsNullOrEmpty(CurrentNode.nextNodeId))
                {
                    MoveToNextNode(CurrentNode.nextNodeId);
                }
                else
                {
                    if (enableDialogueLogging)
                    {
                        LogDebug($"Node '{CurrentNode.nodeId}' has no nextNodeId, ending dialogue");
                    }
                    EndDialogue();
                }
            }
            else
            {
                LogWarning($"Cannot continue: current node type is {CurrentNode.nodeType} (expected Text or Start)");
            }
        }

        private void MoveToNextNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                if (enableDialogueLogging)
                {
                    LogDebug("MoveToNextNode called with empty nodeId, ending dialogue");
                }
                EndDialogue();
                return;
            }

            if (nodeLookup.TryGetValue(nodeId, out var nextNode))
            {
                ProcessNode(nextNode);
            }
            else
            {
                LogError($"Node not found: '{nodeId}' (available nodes: {string.Join(", ", nodeLookup.Keys)})");
                EndDialogue();
            }
        }

        private void UpdateDialogueHistory(DialogueData dialogue, bool isCompleted)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return;

            string dialogueId = dialogue.dialogueId;

            if (!gameState.dialogueHistory.ContainsKey(dialogueId))
            {
                gameState.dialogueHistory[dialogueId] = new DialogueHistoryEntry
                {
                    dialogueId = dialogueId,
                    npcId = dialogue.npcId,
                    viewOrder = ++gameState.globalDialogueViewCounter,
                    firstViewTime = System.DateTime.Now,
                    lastViewTime = System.DateTime.Now,
                    viewCount = 0,
                    selectedChoiceIds = new List<string>(),
                    isCompleted = false
                };
            }

            var entry = gameState.dialogueHistory[dialogueId];
            entry.lastViewTime = System.DateTime.Now;
            entry.viewCount++;

            if (isCompleted)
            {
                entry.isCompleted = true;
            }

            if (enableDetailedLogging)
            {
                LogDebug($"Dialogue history updated: '{dialogueId}' (viewCount: {entry.viewCount}, isCompleted: {entry.isCompleted})");
            }
        }

        private void EndDialogue()
        {
            if (CurrentDialogue != null)
            {
                var gameState = SaveManager.Instance?.CurrentGameState;

                if (gameState != null)
                {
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

                    UpdateDialogueHistory(CurrentDialogue, true);

                    if (gameState.dialogueHistory.TryGetValue(CurrentDialogue.dialogueId, out var historyEntry))
                    {
                        foreach (var choiceId in _selectedChoicesInCurrentDialogue)
                        {
                            if (!historyEntry.selectedChoiceIds.Contains(choiceId))
                            {
                                historyEntry.selectedChoiceIds.Add(choiceId);
                            }
                        }
                    }
                }

                if (enableDialogueLogging)
                {
                    LogDebug($"Dialogue ended: '{CurrentDialogue.dialogueId}'");
                }

                OnDialogueEnded?.Invoke(CurrentDialogue);
            }

            CurrentDialogue = null;
            CurrentNode = null;
            IsInDialogue = false;
            nodeLookup = null;
            _selectedChoicesInCurrentDialogue.Clear();

            StateManager.Instance?.ClearConditionCache();
        }

        public void ForceEndDialogue()
        {
            LogWarning("Force ending dialogue");
            EndDialogue();
        }

        public bool HasDialogueBeenViewed(string dialogueId)
        {
            return StateManager.Instance?.HasDialogueBeenViewed(dialogueId) ?? false;
        }

        public int GetDialogueViewCount(string dialogueId)
        {
            return StateManager.Instance?.GetDialogueViewCount(dialogueId) ?? 0;
        }

        public bool WasChoiceSelectedInDialogue(string dialogueId, string choiceId)
        {
            return StateManager.Instance?.WasChoiceSelectedInDialogue(dialogueId, choiceId) ?? false;
        }

        private void LogDebug(string message)
        {
            Debug.Log($"{LOG_PREFIX} {message}");
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"{LOG_PREFIX} {message}");
        }

        private void LogError(string message)
        {
            Debug.LogError($"{LOG_PREFIX} {message}");
        }
    }
}
