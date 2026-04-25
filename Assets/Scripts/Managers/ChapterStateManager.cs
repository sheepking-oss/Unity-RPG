using UnityEngine;
using RPG.Core;
using System;
using System.Collections.Generic;
using System.Text;

namespace RPG.Managers
{
    public class ChapterStateManager : MonoBehaviour
    {
        public static ChapterStateManager Instance { get; private set; }

        public event System.Action<string, string> OnChapterChanging;
        public event System.Action<string> OnChapterChanged;
        public event System.Action<string> OnChapterStateSaved;
        public event System.Action<string> OnChapterStateLoaded;

        [Header("Debug Settings")]
        [SerializeField]
        private bool enableLogging = true;
        [SerializeField]
        private bool enableDetailedLogging = false;

        [Header("State Settings")]
        [SerializeField]
        private bool persistNPCFavorability = true;
        [SerializeField]
        private bool persistFactionReputation = true;
        [SerializeField]
        private bool persistInventory = true;
        [SerializeField]
        private bool persistPlayerLevel = true;

        public string CurrentChapterId { get; private set; }
        public ChapterState CurrentChapterState { get; private set; }

        private StringBuilder _logBuilder = new StringBuilder();
        private const string LOG_PREFIX = "[ChapterStateManager]";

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

        public bool CanSwitchToChapter(string chapterId)
        {
            if (string.IsNullOrEmpty(chapterId))
            {
                LogWarning("Cannot switch to chapter: chapterId is empty");
                return false;
            }

            var chapterData = DataManager.Instance?.GetChapterData(chapterId);
            if (chapterData == null)
            {
                LogWarning($"Cannot switch to chapter: chapter data not found - {chapterId}");
                return false;
            }

            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
            {
                LogWarning("Cannot switch to chapter: no active game state");
                return false;
            }

            bool conditionsMet = StateManager.Instance.EvaluateAllConditions(chapterData.unlockConditions);
            if (!conditionsMet)
            {
                if (enableDetailedLogging)
                {
                    LogDebug($"Cannot switch to chapter '{chapterId}': unlock conditions not met");
                }
                return false;
            }

            return true;
        }

        public bool SwitchToChapter(string newChapterId)
        {
            if (!CanSwitchToChapter(newChapterId))
            {
                LogWarning($"Cannot switch to chapter: {newChapterId}");
                return false;
            }

            var gameState = SaveManager.Instance.CurrentGameState;
            string oldChapterId = CurrentChapterId;

            OnChapterChanging?.Invoke(oldChapterId, newChapterId);

            if (!string.IsNullOrEmpty(oldChapterId))
            {
                SaveCurrentChapterState(gameState);
            }

            if (enableLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Switching chapter:");
                _logBuilder.AppendLine($"  From: {oldChapterId ?? "(none)"}");
                _logBuilder.AppendLine($"  To: {newChapterId}");
                LogDebug(_logBuilder.ToString());
            }

            LoadChapterState(gameState, newChapterId);

            CurrentChapterId = newChapterId;
            CurrentChapterState = gameState.CurrentChapterState;

            var chapterData = DataManager.Instance.GetChapterData(newChapterId);
            if (chapterData != null && chapterData.onEnterActions != null && chapterData.onEnterActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(chapterData.onEnterActions);
            }

            OnChapterChanged?.Invoke(newChapterId);

            if (enableLogging)
            {
                LogDebug($"Successfully switched to chapter: {newChapterId}");
            }

            return true;
        }

        private void SaveCurrentChapterState(GameState gameState)
        {
            if (string.IsNullOrEmpty(CurrentChapterId) || CurrentChapterState == null)
                return;

            if (enableLogging)
            {
                LogDebug($"Saving chapter state: {CurrentChapterId}");
            }

            var chapterState = gameState.GetOrCreateChapterState(CurrentChapterId);
            chapterState.leaveTime = DateTime.Now;

            if (CurrentChapterState.chapterTaskStates != null)
            {
                chapterState.chapterTaskStates = new Dictionary<string, TaskState>(CurrentChapterState.chapterTaskStates);
            }

            if (CurrentChapterState.chapterClueStates != null)
            {
                chapterState.chapterClueStates = new Dictionary<string, ClueState>(CurrentChapterState.chapterClueStates);
            }

            if (CurrentChapterState.chapterChoiceRecords != null)
            {
                chapterState.chapterChoiceRecords = new Dictionary<string, bool>(CurrentChapterState.chapterChoiceRecords);
            }

            if (CurrentChapterState.chapterDialogueHistory != null)
            {
                chapterState.chapterDialogueHistory = new Dictionary<string, DialogueHistoryEntry>(CurrentChapterState.chapterDialogueHistory);
            }

            if (CurrentChapterState.chapterTaskHistory != null)
            {
                chapterState.chapterTaskHistory = new List<TaskHistoryEntry>(CurrentChapterState.chapterTaskHistory);
            }

            chapterState.chapterTaskCompletionCounter = CurrentChapterState.chapterTaskCompletionCounter;

            if (CurrentChapterState.chapterCustomIntValues != null)
            {
                chapterState.chapterCustomIntValues = new Dictionary<string, int>(CurrentChapterState.chapterCustomIntValues);
            }

            if (CurrentChapterState.chapterCustomStringValues != null)
            {
                chapterState.chapterCustomStringValues = new Dictionary<string, string>(CurrentChapterState.chapterCustomStringValues);
            }

            if (CurrentChapterState.chapterCustomBoolValues != null)
            {
                chapterState.chapterCustomBoolValues = new Dictionary<string, bool>(CurrentChapterState.chapterCustomBoolValues);
            }

            OnChapterStateSaved?.Invoke(CurrentChapterId);

            if (enableDetailedLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Chapter state saved: {CurrentChapterId}");
                _logBuilder.AppendLine($"  Tasks: {chapterState.chapterTaskStates?.Count ?? 0}");
                _logBuilder.AppendLine($"  Clues: {chapterState.chapterClueStates?.Count ?? 0}");
                _logBuilder.AppendLine($"  Choices: {chapterState.chapterChoiceRecords?.Count ?? 0}");
                LogDebug(_logBuilder.ToString());
            }
        }

        private void LoadChapterState(GameState gameState, string chapterId)
        {
            if (enableLogging)
            {
                LogDebug($"Loading chapter state: {chapterId}");
            }

            var chapterState = gameState.GetOrCreateChapterState(chapterId);

            if (!chapterState.isInitialized)
            {
                chapterState.isInitialized = true;
                chapterState.enterTime = DateTime.Now;
            }

            gameState.SetCurrentChapter(chapterId);
            CurrentChapterState = chapterState;

            OnChapterStateLoaded?.Invoke(chapterId);

            if (enableDetailedLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Chapter state loaded: {chapterId}");
                _logBuilder.AppendLine($"  IsInitialized: {chapterState.isInitialized}");
                _logBuilder.AppendLine($"  Tasks: {chapterState.chapterTaskStates?.Count ?? 0}");
                _logBuilder.AppendLine($"  Clues: {chapterState.chapterClueStates?.Count ?? 0}");
                LogDebug(_logBuilder.ToString());
            }
        }

        public bool HasChapterState(string chapterId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            return gameState.chapterStates.ContainsKey(chapterId);
        }

        public ChapterState GetChapterState(string chapterId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return null;

            gameState.TryGetChapterState(chapterId, out var state);
            return state;
        }

        public void ClearChapterState(string chapterId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return;

            gameState.ClearChapterState(chapterId);

            if (enableLogging)
            {
                LogDebug($"Cleared chapter state: {chapterId}");
            }
        }

        public void RemoveChapterState(string chapterId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return;

            gameState.RemoveChapterState(chapterId);

            if (enableLogging)
            {
                LogDebug($"Removed chapter state: {chapterId}");
            }
        }

        public void ClearAllChapterStates()
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return;

            gameState.chapterStates.Clear();
            CurrentChapterState = null;
            CurrentChapterId = null;
            gameState.ClearCurrentChapterState();

            if (enableLogging)
            {
                LogDebug("Cleared all chapter states");
            }
        }

        public Dictionary<string, TaskState> GetCurrentChapterTasks()
        {
            if (CurrentChapterState == null)
                return new Dictionary<string, TaskState>();

            return CurrentChapterState.chapterTaskStates ?? new Dictionary<string, TaskState>();
        }

        public Dictionary<string, ClueState> GetCurrentChapterClues()
        {
            if (CurrentChapterState == null)
                return new Dictionary<string, ClueState>();

            return CurrentChapterState.chapterClueStates ?? new Dictionary<string, ClueState>();
        }

        public Dictionary<string, bool> GetCurrentChapterChoices()
        {
            if (CurrentChapterState == null)
                return new Dictionary<string, bool>();

            return CurrentChapterState.chapterChoiceRecords ?? new Dictionary<string, bool>();
        }

        public void AddOrUpdateTaskState(TaskState taskState)
        {
            if (CurrentChapterState == null)
            {
                LogWarning("Cannot add task state: no current chapter");
                return;
            }

            if (CurrentChapterState.chapterTaskStates == null)
            {
                CurrentChapterState.chapterTaskStates = new Dictionary<string, TaskState>();
            }

            CurrentChapterState.chapterTaskStates[taskState.taskId] = taskState;

            if (enableDetailedLogging)
            {
                LogDebug($"Updated task state: {taskState.taskId} (status: {taskState.status})");
            }
        }

        public bool TryGetTaskState(string taskId, out TaskState taskState)
        {
            taskState = null;

            if (CurrentChapterState == null)
                return false;

            if (CurrentChapterState.chapterTaskStates == null)
                return false;

            return CurrentChapterState.chapterTaskStates.TryGetValue(taskId, out taskState);
        }

        public void AddOrUpdateClueState(ClueState clueState)
        {
            if (CurrentChapterState == null)
            {
                LogWarning("Cannot add clue state: no current chapter");
                return;
            }

            if (CurrentChapterState.chapterClueStates == null)
            {
                CurrentChapterState.chapterClueStates = new Dictionary<string, ClueState>();
            }

            CurrentChapterState.chapterClueStates[clueState.clueId] = clueState;

            if (enableDetailedLogging)
            {
                LogDebug($"Updated clue state: {clueState.clueId} (collected: {clueState.isCollected})");
            }
        }

        public bool TryGetClueState(string clueId, out ClueState clueState)
        {
            clueState = null;

            if (CurrentChapterState == null)
                return false;

            if (CurrentChapterState.chapterClueStates == null)
                return false;

            return CurrentChapterState.chapterClueStates.TryGetValue(clueId, out clueState);
        }

        public void RecordChapterChoice(string choiceId, bool value = true)
        {
            if (CurrentChapterState == null)
            {
                LogWarning("Cannot record choice: no current chapter");
                return;
            }

            if (CurrentChapterState.chapterChoiceRecords == null)
            {
                CurrentChapterState.chapterChoiceRecords = new Dictionary<string, bool>();
            }

            CurrentChapterState.chapterChoiceRecords[choiceId] = value;

            if (enableDetailedLogging)
            {
                LogDebug($"Recorded chapter choice: {choiceId} = {value}");
            }
        }

        public bool HasMadeChapterChoice(string choiceId)
        {
            if (CurrentChapterState == null)
                return false;

            if (CurrentChapterState.chapterChoiceRecords == null)
                return false;

            return CurrentChapterState.chapterChoiceRecords.TryGetValue(choiceId, out var value) && value;
        }

        public int GetChapterCustomInt(string key, int defaultValue = 0)
        {
            if (CurrentChapterState == null)
                return defaultValue;

            if (CurrentChapterState.chapterCustomIntValues == null)
                return defaultValue;

            return CurrentChapterState.chapterCustomIntValues.TryGetValue(key, out var value) ? value : defaultValue;
        }

        public void SetChapterCustomInt(string key, int value)
        {
            if (CurrentChapterState == null)
                return;

            if (CurrentChapterState.chapterCustomIntValues == null)
            {
                CurrentChapterState.chapterCustomIntValues = new Dictionary<string, int>();
            }

            CurrentChapterState.chapterCustomIntValues[key] = value;

            if (enableDetailedLogging)
            {
                LogDebug($"Set chapter custom int: {key} = {value}");
            }
        }

        public string GetChapterCustomString(string key, string defaultValue = "")
        {
            if (CurrentChapterState == null)
                return defaultValue;

            if (CurrentChapterState.chapterCustomStringValues == null)
                return defaultValue;

            return CurrentChapterState.chapterCustomStringValues.TryGetValue(key, out var value) ? value : defaultValue;
        }

        public void SetChapterCustomString(string key, string value)
        {
            if (CurrentChapterState == null)
                return;

            if (CurrentChapterState.chapterCustomStringValues == null)
            {
                CurrentChapterState.chapterCustomStringValues = new Dictionary<string, string>();
            }

            CurrentChapterState.chapterCustomStringValues[key] = value;

            if (enableDetailedLogging)
            {
                LogDebug($"Set chapter custom string: {key} = '{value}'");
            }
        }

        public bool GetChapterCustomBool(string key, bool defaultValue = false)
        {
            if (CurrentChapterState == null)
                return defaultValue;

            if (CurrentChapterState.chapterCustomBoolValues == null)
                return defaultValue;

            return CurrentChapterState.chapterCustomBoolValues.TryGetValue(key, out var value) ? value : defaultValue;
        }

        public void SetChapterCustomBool(string key, bool value)
        {
            if (CurrentChapterState == null)
                return;

            if (CurrentChapterState.chapterCustomBoolValues == null)
            {
                CurrentChapterState.chapterCustomBoolValues = new Dictionary<string, bool>();
            }

            CurrentChapterState.chapterCustomBoolValues[key] = value;

            if (enableDetailedLogging)
            {
                LogDebug($"Set chapter custom bool: {key} = {value}");
            }
        }

        private void LogDebug(string message)
        {
            Debug.Log($"{LOG_PREFIX} {message}");
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"{LOG_PREFIX} {message}");
        }
    }
}
