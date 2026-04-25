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

        private ChapterState GetCurrentChapterState()
        {
            var gameState = GetCurrentState();
            return gameState?.CurrentChapterState;
        }

        #region Global State - Favorability & Reputation

        public int GetFavorability(string npcId)
        {
            var state = GetCurrentState();
            if (state == null) return 0;

            if (state.globalNPCStates.TryGetValue(npcId, out var npcState))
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

            if (state.globalNPCStates.TryGetValue(npcId, out var npcState))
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

            if (!state.globalNPCStates.ContainsKey(npcId))
            {
                var npcData = DataManager.Instance?.GetNPCData(npcId);
                int baseFavorability = npcData != null ? npcData.baseFavorability : 50;

                state.globalNPCStates[npcId] = new NPCState
                {
                    npcId = npcId,
                    favorability = baseFavorability,
                    favorabilityLevel = CalculateFavorabilityLevel(baseFavorability)
                };
            }

            var npcState = state.globalNPCStates[npcId];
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

            if (!state.globalNPCStates.ContainsKey(npcId))
            {
                state.globalNPCStates[npcId] = new NPCState { npcId = npcId };
            }

            var npcState = state.globalNPCStates[npcId];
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

            if (state.globalFactionStates.TryGetValue(factionId, out var factionState))
            {
                return factionState.reputation;
            }
            return 0;
        }

        public ReputationLevel GetReputationLevel(string factionId)
        {
            var state = GetCurrentState();
            if (state == null) return ReputationLevel.Neutral;

            if (state.globalFactionStates.TryGetValue(factionId, out var factionState))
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

            if (!state.globalFactionStates.ContainsKey(factionId))
            {
                state.globalFactionStates[factionId] = new FactionState
                {
                    factionId = factionId,
                    reputation = 0,
                    reputationLevel = ReputationLevel.Neutral
                };
            }

            var factionState = state.globalFactionStates[factionId];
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

            if (!state.globalFactionStates.ContainsKey(factionId))
            {
                state.globalFactionStates[factionId] = new FactionState { factionId = factionId };
            }

            var factionState = state.globalFactionStates[factionId];
            factionState.reputation = newValue;
            factionState.reputationLevel = CalculateReputationLevel(newValue);

            OnReputationChanged?.Invoke(factionId, newValue);

            if (enableConditionLogging)
            {
                LogDebug($"Reputation for '{factionId}' set: {oldValue} -> {newValue}");
            }
        }

        #endregion

        #region Choice Records

        public bool HasMadeGlobalChoice(string choiceId)
        {
            var state = GetCurrentState();
            if (state == null) return false;

            return state.globalChoiceRecords.ContainsKey(choiceId) && state.globalChoiceRecords[choiceId];
        }

        public void RecordGlobalChoice(string choiceId, bool value = true)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot record choice: no active game state");
                return;
            }

            bool oldValue = HasMadeGlobalChoice(choiceId);
            state.globalChoiceRecords[choiceId] = value;

            OnChoiceRecorded?.Invoke(choiceId);

            if (enableConditionLogging)
            {
                LogDebug($"Global choice recorded: '{choiceId}' = {value} (was {oldValue})");
            }
        }

        public bool HasMadeChapterChoice(string choiceId)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return false;

            return chapterState.chapterChoiceRecords.ContainsKey(choiceId) && 
                   chapterState.chapterChoiceRecords[choiceId];
        }

        public void RecordChapterChoice(string choiceId, bool value = true)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null)
            {
                LogWarning($"Cannot record chapter choice: no active chapter state");
                return;
            }

            bool oldValue = HasMadeChapterChoice(choiceId);
            chapterState.chapterChoiceRecords[choiceId] = value;

            OnChoiceRecorded?.Invoke(choiceId);

            if (enableConditionLogging)
            {
                LogDebug($"Chapter choice recorded: '{choiceId}' = {value} (was {oldValue})");
            }
        }

        public bool HasMadeChoice(string choiceId)
        {
            return HasMadeGlobalChoice(choiceId) || HasMadeChapterChoice(choiceId);
        }

        public void RecordChoice(string choiceId, bool value = true)
        {
            RecordChapterChoice(choiceId, value);
        }

        #endregion

        #region Custom Values

        public int GetGlobalCustomInt(string key, int defaultValue = 0)
        {
            var state = GetCurrentState();
            if (state == null) return defaultValue;

            if (state.globalCustomIntValues.TryGetValue(key, out var value))
            {
                return value;
            }
            return defaultValue;
        }

        public void SetGlobalCustomInt(string key, int value)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot set custom int: no active game state");
                return;
            }

            int oldValue = GetGlobalCustomInt(key);
            state.globalCustomIntValues[key] = value;
            OnCustomIntChanged?.Invoke(key, value);

            if (enableConditionLogging)
            {
                LogDebug($"Global custom int '{key}' set: {oldValue} -> {value}");
            }
        }

        public int GetChapterCustomInt(string key, int defaultValue = 0)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return defaultValue;

            if (chapterState.chapterCustomIntValues.TryGetValue(key, out var value))
            {
                return value;
            }
            return defaultValue;
        }

        public void SetChapterCustomInt(string key, int value)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null)
            {
                LogWarning($"Cannot set chapter custom int: no active chapter state");
                return;
            }

            int oldValue = GetChapterCustomInt(key);
            chapterState.chapterCustomIntValues[key] = value;
            OnCustomIntChanged?.Invoke(key, value);

            if (enableConditionLogging)
            {
                LogDebug($"Chapter custom int '{key}' set: {oldValue} -> {value}");
            }
        }

        public int GetCustomInt(string key, int defaultValue = 0)
        {
            int chapterValue = GetChapterCustomInt(key, int.MinValue);
            if (chapterValue != int.MinValue)
                return chapterValue;

            return GetGlobalCustomInt(key, defaultValue);
        }

        public void SetCustomInt(string key, int value)
        {
            SetChapterCustomInt(key, value);
        }

        public string GetGlobalCustomString(string key, string defaultValue = "")
        {
            var state = GetCurrentState();
            if (state == null) return defaultValue;

            if (state.globalCustomStringValues.TryGetValue(key, out var value))
            {
                return value;
            }
            return defaultValue;
        }

        public void SetGlobalCustomString(string key, string value)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot set custom string: no active game state");
                return;
            }

            string oldValue = GetGlobalCustomString(key);
            state.globalCustomStringValues[key] = value;
            OnCustomStringChanged?.Invoke(key, value);

            if (enableConditionLogging)
            {
                LogDebug($"Global custom string '{key}' set: '{oldValue}' -> '{value}'");
            }
        }

        public string GetChapterCustomString(string key, string defaultValue = "")
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return defaultValue;

            if (chapterState.chapterCustomStringValues.TryGetValue(key, out var value))
            {
                return value;
            }
            return defaultValue;
        }

        public void SetChapterCustomString(string key, string value)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null)
            {
                LogWarning($"Cannot set chapter custom string: no active chapter state");
                return;
            }

            string oldValue = GetChapterCustomString(key);
            chapterState.chapterCustomStringValues[key] = value;
            OnCustomStringChanged?.Invoke(key, value);

            if (enableConditionLogging)
            {
                LogDebug($"Chapter custom string '{key}' set: '{oldValue}' -> '{value}'");
            }
        }

        public string GetCustomString(string key, string defaultValue = "")
        {
            string chapterValue = GetChapterCustomString(key, null);
            if (chapterValue != null)
                return chapterValue;

            return GetGlobalCustomString(key, defaultValue);
        }

        public void SetCustomString(string key, string value)
        {
            SetChapterCustomString(key, value);
        }

        public bool GetGlobalCustomBool(string key, bool defaultValue = false)
        {
            var state = GetCurrentState();
            if (state == null) return defaultValue;

            if (state.globalCustomBoolValues.TryGetValue(key, out var value))
            {
                return value;
            }
            return defaultValue;
        }

        public void SetGlobalCustomBool(string key, bool value)
        {
            var state = GetCurrentState();
            if (state == null)
            {
                LogWarning($"Cannot set custom bool: no active game state");
                return;
            }

            bool oldValue = GetGlobalCustomBool(key);
            state.globalCustomBoolValues[key] = value;
            OnCustomBoolChanged?.Invoke(key, value);

            if (enableConditionLogging)
            {
                LogDebug($"Global custom bool '{key}' set: {oldValue} -> {value}");
            }
        }

        public bool GetChapterCustomBool(string key, bool defaultValue = false)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return defaultValue;

            if (chapterState.chapterCustomBoolValues.TryGetValue(key, out var value))
            {
                return value;
            }
            return defaultValue;
        }

        public void SetChapterCustomBool(string key, bool value)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null)
            {
                LogWarning($"Cannot set chapter custom bool: no active chapter state");
                return;
            }

            bool oldValue = GetChapterCustomBool(key);
            chapterState.chapterCustomBoolValues[key] = value;
            OnCustomBoolChanged?.Invoke(key, value);

            if (enableConditionLogging)
            {
                LogDebug($"Chapter custom bool '{key}' set: {oldValue} -> {value}");
            }
        }

        public bool GetCustomBool(string key, bool defaultValue = false)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState != null && chapterState.chapterCustomBoolValues.ContainsKey(key))
            {
                return chapterState.chapterCustomBoolValues[key];
            }

            return GetGlobalCustomBool(key, defaultValue);
        }

        public void SetCustomBool(string key, bool value)
        {
            SetChapterCustomBool(key, value);
        }

        #endregion

        #region Chapter Management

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
            state.SetCurrentChapter(chapterId);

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

        #endregion

        #region Ending Management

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

        #endregion

        #region Task History & Order

        public int GetTaskCompletionOrder(string taskId)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return -1;

            return chapterState.GetTaskCompletionOrder(taskId);
        }

        public bool WasTaskCompletedBefore(string taskIdA, string taskIdB)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return false;

            return chapterState.WasTaskCompletedBefore(taskIdA, taskIdB);
        }

        public List<string> GetCompletedTasksInOrder(TaskType type)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return new List<string>();

            return chapterState.GetCompletedTasksInOrder(type);
        }

        #endregion

        #region Dialogue History

        public bool HasDialogueBeenViewed(string dialogueId)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return false;

            return chapterState.chapterDialogueHistory.ContainsKey(dialogueId);
        }

        public int GetDialogueViewCount(string dialogueId)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return 0;

            if (chapterState.chapterDialogueHistory.TryGetValue(dialogueId, out var entry))
            {
                return entry.viewCount;
            }
            return 0;
        }

        public bool WasChoiceSelectedInDialogue(string dialogueId, string choiceId)
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null) return false;

            if (chapterState.chapterDialogueHistory.TryGetValue(dialogueId, out var entry))
            {
                return entry.selectedChoiceIds?.Contains(choiceId) ?? false;
            }
            return false;
        }

        #endregion

        #region Condition Evaluation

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

        #endregion

        #region Helper Methods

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

        #endregion
    }
}
