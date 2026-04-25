using UnityEngine;
using RPG.Core;
using System.Collections.Generic;
using System.Text;

namespace RPG.Managers
{
    public class StateManager : MonoBehaviour
    {
        public static StateManager Instance { get; private set; }

        public event System.Action<string, int> OnFavorabilityChanged;
        public event System.Action<string, int> OnReputationChanged;
        public event System.Action<string> OnChoiceRecorded;
        public event System.Action<string, int> OnCustomIntChanged;
        public event System.Action<string, string> OnCustomStringChanged;
        public event System.Action<string, bool> OnCustomBoolChanged;

        [Header("Debug Settings")]
        [SerializeField]
        private bool enableConditionLogging = true;
        [SerializeField]
        private bool enableDetailedLogging = false;

        private StringBuilder _logBuilder = new StringBuilder();
        private const string LOG_PREFIX = "[StateManager]";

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

        private GameState GetCurrentState()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.HasActiveSave)
            {
                return SaveManager.Instance.CurrentGameState;
            }
            return null;
        }

        public int GetFavorability(string npcId)
        {
            var state = GetCurrentState();
            if (state == null) return 0;

            if (state.npcStates.TryGetValue(npcId, out var npcState))
            {
                return npcState.favorability;
            }

            var npcData = DataManager.Instance?.GetNPCData(npcId);
            if (npcData != null)
            {
                return npcData.baseFavorability;
            }

            return 50;
        }

        public FavorabilityLevel GetFavorabilityLevel(string npcId)
        {
            var state = GetCurrentState();
            if (state == null) return FavorabilityLevel.Neutral;

            if (state.npcStates.TryGetValue(npcId, out var npcState))
            {
                return npcState.favorabilityLevel;
            }
            return FavorabilityLevel.Neutral;
        }

        public void ModifyFavorability(string npcId, int amount)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot modify favorability: no active game state");
                return;
            }

            int oldValue = GetFavorability(npcId);

            if (!state.npcStates.ContainsKey(npcId))
            {
                var npcData = DataManager.Instance?.GetNPCData(npcId);
                int baseFavorability = npcData != null ? npcData.baseFavorability : 50;

                state.npcStates[npcId] = new NPCState
                {
                    npcId = npcId,
                    favorability = baseFavorability,
                    favorabilityLevel = CalculateFavorabilityLevel(baseFavorability)
                };
            }

            var npcState = state.npcStates[npcId];
            int newValue = Mathf.Clamp(npcState.favorability + amount, -100, 100);
            npcState.favorability = newValue;
            npcState.favorabilityLevel = CalculateFavorabilityLevel(newValue);

            OnFavorabilityChanged?.Invoke(npcId, newValue);

            if (enableConditionLogging)
            {
                LogDebug($"Favorability for '{npcId}' changed: {oldValue} -> {newValue} (delta: {amount})");
            }
        }

        public void SetFavorability(string npcId, int value)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot set favorability: no active game state");
                return;
            }

            int oldValue = GetFavorability(npcId);
            int newValue = Mathf.Clamp(value, -100, 100);

            if (!state.npcStates.ContainsKey(npcId))
            {
                state.npcStates[npcId] = new NPCState { npcId = npcId };
            }

            var npcState = state.npcStates[npcId];
            npcState.favorability = newValue;
            npcState.favorabilityLevel = CalculateFavorabilityLevel(newValue);

            OnFavorabilityChanged?.Invoke(npcId, newValue);

            if (enableConditionLogging)
            {
                LogDebug($"Favorability for '{npcId}' set: {oldValue} -> {newValue}");
            }
        }

        public int GetReputation(string factionId)
        {
            var state = GetCurrentState();
            if (state == null) return 0;

            if (state.factionStates.TryGetValue(factionId, out var factionState))
            {
                return factionState.reputation;
            }
            return 0;
        }

        public ReputationLevel GetReputationLevel(string factionId)
        {
            var state = GetCurrentState();
            if (state == null) return ReputationLevel.Neutral;

            if (state.factionStates.TryGetValue(factionId, out var factionState))
            {
                return factionState.reputationLevel;
            }
            return ReputationLevel.Neutral;
        }

        public void ModifyReputation(string factionId, int amount)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot modify reputation: no active game state");
                return;
            }

            int oldValue = GetReputation(factionId);

            if (!state.factionStates.ContainsKey(factionId))
            {
                state.factionStates[factionId] = new FactionState
                {
                    factionId = factionId,
                    reputation = 0,
                    reputationLevel = ReputationLevel.Neutral
                };
            }

            var factionState = state.factionStates[factionId];
            int newValue = Mathf.Clamp(factionState.reputation + amount, -1000, 1000);
            factionState.reputation = newValue;
            factionState.reputationLevel = CalculateReputationLevel(newValue);

            OnReputationChanged?.Invoke(factionId, newValue);

            if (enableConditionLogging)
            {
                LogDebug($"Reputation for '{factionId}' changed: {oldValue} -> {newValue} (delta: {amount})");
            }
        }

        public void SetReputation(string factionId, int value)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot set reputation: no active game state");
                return;
            }

            int oldValue = GetReputation(factionId);
            int newValue = Mathf.Clamp(value, -1000, 1000);

            if (!state.factionStates.ContainsKey(factionId))
            {
                state.factionStates[factionId] = new FactionState { factionId = factionId };
            }

            var factionState = state.factionStates[factionId];
            factionState.reputation = newValue;
            factionState.reputationLevel = CalculateReputationLevel(newValue);

            OnReputationChanged?.Invoke(factionId, newValue);

            if (enableConditionLogging)
            {
                LogDebug($"Reputation for '{factionId}' set: {oldValue} -> {newValue}");
            }
        }

        public bool HasMadeChoice(string choiceId)
        {
            var state = GetCurrentState();
            if (state == null) return false;

            return state.choiceRecords.ContainsKey(choiceId) && state.choiceRecords[choiceId];
        }

        public void RecordChoice(string choiceId, bool value = true)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot record choice: no active game state");
                return;
            }

            bool oldValue = HasMadeChoice(choiceId);
            state.choiceRecords[choiceId] = value;

            OnChoiceRecorded?.Invoke(choiceId);

            if (enableConditionLogging)
            {
                LogDebug($"Choice recorded: '{choiceId}' = {value} (was {oldValue})");
            }
        }

        public int GetCustomInt(string key, int defaultValue = 0)
        {
            var state = GetCurrentState();
            if (state == null) return defaultValue;

            if (state.customIntValues.TryGetValue(key, out var value))
            {
                return value;
            }
            return defaultValue;
        }

        public void SetCustomInt(string key, int value)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot set custom int: no active game state");
                return;
            }

            int oldValue = GetCustomInt(key);
            state.customIntValues[key] = value;
            OnCustomIntChanged?.Invoke(key, value);

            if (enableConditionLogging)
            {
                LogDebug($"Custom int '{key}' set: {oldValue} -> {value}");
            }
        }

        public void ModifyCustomInt(string key, int amount)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot modify custom int: no active game state");
                return;
            }

            int oldValue = GetCustomInt(key);

            if (!state.customIntValues.ContainsKey(key))
            {
                state.customIntValues[key] = 0;
            }

            state.customIntValues[key] += amount;
            int newValue = state.customIntValues[key];

            OnCustomIntChanged?.Invoke(key, newValue);

            if (enableConditionLogging)
            {
                LogDebug($"Custom int '{key}' modified: {oldValue} -> {newValue} (delta: {amount})");
            }
        }

        public string GetCustomString(string key, string defaultValue = "")
        {
            var state = GetCurrentState();
            if (state == null) return defaultValue;

            if (state.customStringValues.TryGetValue(key, out var value))
            {
                return value;
            }
            return defaultValue;
        }

        public void SetCustomString(string key, string value)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot set custom string: no active game state");
                return;
            }

            string oldValue = GetCustomString(key);
            state.customStringValues[key] = value;
            OnCustomStringChanged?.Invoke(key, value);

            if (enableConditionLogging)
            {
                LogDebug($"Custom string '{key}' set: '{oldValue}' -> '{value}'");
            }
        }

        public bool GetCustomBool(string key, bool defaultValue = false)
        {
            var state = GetCurrentState();
            if (state == null) return defaultValue;

            if (state.customBoolValues.TryGetValue(key, out var value))
            {
                return value;
            }
            return defaultValue;
        }

        public void SetCustomBool(string key, bool value)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot set custom bool: no active game state");
                return;
            }

            bool oldValue = GetCustomBool(key);
            state.customBoolValues[key] = value;
            OnCustomBoolChanged?.Invoke(key, value);

            if (enableConditionLogging)
            {
                LogDebug($"Custom bool '{key}' set: {oldValue} -> {value}");
            }
        }

        public void ToggleCustomBool(string key)
        {
            var current = GetCustomBool(key);
            SetCustomBool(key, !current);
        }

        public string GetCurrentChapterId()
        {
            var state = GetCurrentState();
            return state?.currentChapterId;
        }

        public void SetCurrentChapterId(string chapterId)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot set chapter: no active game state");
                return;
            }

            string oldChapter = state.currentChapterId;
            state.currentChapterId = chapterId;

            if (!state.completedChapterIds.Contains(chapterId))
            {
                state.completedChapterIds.Add(chapterId);
            }

            if (enableConditionLogging)
            {
                LogDebug($"Chapter changed: {oldChapter} -> {chapterId}");
            }
        }

        public bool HasCompletedChapter(string chapterId)
        {
            var state = GetCurrentState();
            if (state == null) return false;

            return state.completedChapterIds.Contains(chapterId);
        }

        public bool IsEndingUnlocked(string endingId)
        {
            var state = GetCurrentState();
            if (state == null) return false;

            return state.unlockedEndingIds.Contains(endingId);
        }

        public void UnlockEnding(string endingId)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot unlock ending: no active game state");
                return;
            }

            if (!state.unlockedEndingIds.Contains(endingId))
            {
                state.unlockedEndingIds.Add(endingId);
                if (enableConditionLogging)
                {
                    LogDebug($"Ending unlocked: {endingId}");
                }
            }
        }

        public int GetTaskCompletionOrder(string taskId)
        {
            var state = GetCurrentState();
            if (state == null) return -1;

            return state.GetTaskCompletionOrder(taskId);
        }

        public bool WasTaskCompletedBefore(string taskIdA, string taskIdB)
        {
            var state = GetCurrentState();
            if (state == null) return false;

            return state.WasTaskCompletedBefore(taskIdA, taskIdB);
        }

        public List<string> GetCompletedTasksInOrder(TaskType type)
        {
            var state = GetCurrentState();
            if (state == null) return new List<string>();

            return state.GetCompletedTasksInOrder(type);
        }

        public bool HasDialogueBeenViewed(string dialogueId)
        {
            var state = GetCurrentState();
            if (state == null) return false;

            return state.dialogueHistory.ContainsKey(dialogueId);
        }

        public int GetDialogueViewCount(string dialogueId)
        {
            var state = GetCurrentState();
            if (state == null) return 0;

            if (state.dialogueHistory.TryGetValue(dialogueId, out var entry))
            {
                return entry.viewCount;
            }
            return 0;
        }

        public bool WasChoiceSelectedInDialogue(string dialogueId, string choiceId)
        {
            var state = GetCurrentState();
            if (state == null) return false;

            if (state.dialogueHistory.TryGetValue(dialogueId, out var entry))
            {
                return entry.selectedChoiceIds?.Contains(choiceId) ?? false;
            }
            return false;
        }

        public bool EvaluateCondition(ConditionData condition)
        {
            if (condition == null)
            {
                if (enableDetailedLogging)
                {
                    LogDebug("Condition is null, returning true by default");
                }
                return true;
            }

            var engine = ConditionEvaluationEngine.Instance;
            var result = engine.EvaluateSingleCondition(condition, 0);

            if (enableDetailedLogging)
            {
                LogDebug($"Condition evaluated: {condition.conditionType} (target: {condition.targetId}) -> {result.Success}");
                if (!result.Success && !string.IsNullOrEmpty(result.FailureReason))
                {
                    LogDebug($"  Failure reason: {result.FailureReason}");
                }
            }

            return result.Success;
        }

        public bool EvaluateAllConditions(List<ConditionData> conditions)
        {
            if (conditions == null || conditions.Count == 0)
            {
                if (enableDetailedLogging)
                {
                    LogDebug("Condition list is empty, returning true by default");
                }
                return true;
            }

            if (enableConditionLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Evaluating {conditions.Count} condition(s):");
            }

            for (int i = 0; i < conditions.Count; i++)
            {
                var condition = conditions[i];
                var result = EvaluateCondition(condition);

                if (enableConditionLogging)
                {
                    _logBuilder.AppendLine($"  [{i + 1}] {condition.conditionType}: target='{condition.targetId}', intValue={condition.intValue}");
                    _logBuilder.AppendLine($"      -> {result}");
                }

                if (!result)
                {
                    if (enableConditionLogging)
                    {
                        _logBuilder.AppendLine("  RESULT: ALL CONDITIONS NOT MET (failed early)");
                        LogDebug(_logBuilder.ToString());
                    }
                    return false;
                }
            }

            if (enableConditionLogging)
            {
                _logBuilder.AppendLine("  RESULT: ALL CONDITIONS MET");
                LogDebug(_logBuilder.ToString());
            }

            return true;
        }

        public bool EvaluateConditionGroup(ConditionGroupData group, out List<ConditionEvaluationEngine.EvaluationResult> results)
        {
            var engine = ConditionEvaluationEngine.Instance;
            return engine.EvaluateConditionGroup(group, out results);
        }

        public void ClearConditionCache()
        {
            var engine = ConditionEvaluationEngine.Instance;
            engine.ClearCache();
            LogDebug("Condition cache cleared");
        }

        private FavorabilityLevel CalculateFavorabilityLevel(int favorability)
        {
            if (favorability < -50) return FavorabilityLevel.Enemy;
            if (favorability < -10) return FavorabilityLevel.Dislike;
            if (favorability < 30) return FavorabilityLevel.Neutral;
            if (favorability < 60) return FavorabilityLevel.Friendly;
            if (favorability < 85) return FavorabilityLevel.Trusted;
            return FavorabilityLevel.Loved;
        }

        private ReputationLevel CalculateReputationLevel(int reputation)
        {
            if (reputation < -500) return ReputationLevel.Hated;
            if (reputation < -300) return ReputationLevel.Hostile;
            if (reputation < -100) return ReputationLevel.Unfriendly;
            if (reputation < 100) return ReputationLevel.Neutral;
            if (reputation < 300) return ReputationLevel.Friendly;
            if (reputation < 500) return ReputationLevel.Honored;
            return ReputationLevel.Revered;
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
