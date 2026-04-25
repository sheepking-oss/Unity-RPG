using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Managers
{
    public class ActionExecutor : MonoBehaviour
    {
        public static ActionExecutor Instance { get; private set; }

        public event System.Action<ActionData> OnActionExecuted;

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

        public void ExecuteAction(ActionData action)
        {
            if (action == null) return;

            switch (action.actionType)
            {
                case ActionType.StartTask:
                    StartTask(action.targetId);
                    break;

                case ActionType.CompleteTask:
                    CompleteTask(action.targetId);
                    break;

                case ActionType.UpdateTaskProgress:
                    UpdateTaskProgress(action.targetId, action.intValue);
                    break;

                case ActionType.AddItem:
                    AddItem(action.targetId, action.intValue);
                    break;

                case ActionType.RemoveItem:
                    RemoveItem(action.targetId, action.intValue);
                    break;

                case ActionType.AddClue:
                    AddClue(action.targetId);
                    break;

                case ActionType.RemoveClue:
                    RemoveClue(action.targetId);
                    break;

                case ActionType.ModifyFavorability:
                    ModifyFavorability(action.targetId, action.intValue);
                    break;

                case ActionType.ModifyReputation:
                    ModifyReputation(action.targetId, action.intValue);
                    break;

                case ActionType.AdvanceChapter:
                    AdvanceChapter(action.targetId);
                    break;

                case ActionType.TriggerCutscene:
                    TriggerCutscene(action.targetId);
                    break;

                case ActionType.ChangeScene:
                    ChangeScene(action.stringValue);
                    break;

                case ActionType.RecordChoice:
                    RecordChoice(action.targetId, action.boolValue);
                    break;

                case ActionType.UnlockEnding:
                    UnlockEnding(action.targetId);
                    break;

                case ActionType.Custom:
                    ExecuteCustomAction(action);
                    break;
            }

            OnActionExecuted?.Invoke(action);
        }

        public void ExecuteActions(List<ActionData> actions)
        {
            if (actions == null) return;

            foreach (var action in actions)
            {
                ExecuteAction(action);
            }
        }

        private void StartTask(string taskId)
        {
            TaskManager.Instance?.StartTask(taskId);
        }

        private void CompleteTask(string taskId)
        {
            TaskManager.Instance?.CompleteTask(taskId);
        }

        private void UpdateTaskProgress(string taskId, int amount)
        {
            TaskManager.Instance?.UpdateTaskProgress(taskId, amount);
        }

        private void AddItem(string itemId, int count)
        {
            InventoryManager.Instance?.AddItem(itemId, count);
        }

        private void RemoveItem(string itemId, int count)
        {
            InventoryManager.Instance?.RemoveItem(itemId, count);
        }

        private void AddClue(string clueId)
        {
            ClueManager.Instance?.CollectClue(clueId);
        }

        private void RemoveClue(string clueId)
        {
            ClueManager.Instance?.RemoveClue(clueId);
        }

        private void ModifyFavorability(string npcId, int amount)
        {
            StateManager.Instance?.ModifyFavorability(npcId, amount);
        }

        private void ModifyReputation(string factionId, int amount)
        {
            StateManager.Instance?.ModifyReputation(factionId, amount);
        }

        private void AdvanceChapter(string nextChapterId)
        {
            ChapterManager.Instance?.AdvanceToChapter(nextChapterId);
        }

        private void TriggerCutscene(string cutsceneId)
        {
            Debug.Log($"[ActionExecutor] Triggering cutscene: {cutsceneId}");
        }

        private void ChangeScene(string sceneName)
        {
            Debug.Log($"[ActionExecutor] Changing scene: {sceneName}");
        }

        private void RecordChoice(string choiceId, bool value)
        {
            StateManager.Instance?.RecordChoice(choiceId, value);
        }

        private void UnlockEnding(string endingId)
        {
            StateManager.Instance?.UnlockEnding(endingId);
        }

        private void ExecuteCustomAction(ActionData action)
        {
            if (string.IsNullOrEmpty(action.customLogicId))
                return;

            switch (action.customLogicId.ToLower())
            {
                case "set_custom_int":
                    StateManager.Instance?.SetCustomInt(action.stringValue, action.intValue);
                    break;

                case "set_custom_bool":
                    StateManager.Instance?.SetCustomBool(action.stringValue, action.boolValue);
                    break;

                case "set_custom_string":
                    StateManager.Instance?.SetCustomString(action.stringValue, action.targetId);
                    break;

                case "check_ending":
                    EndingManager.Instance?.CheckAndTriggerEnding();
                    break;

                default:
                    Debug.LogWarning($"[ActionExecutor] Unknown custom action: {action.customLogicId}");
                    break;
            }
        }
    }
}
