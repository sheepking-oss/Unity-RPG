using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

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
            return 0;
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
            if (state == null) return;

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
            npcState.favorability = Mathf.Clamp(npcState.favorability + amount, -100, 100);
            npcState.favorabilityLevel = CalculateFavorabilityLevel(npcState.favorability);

            OnFavorabilityChanged?.Invoke(npcId, npcState.favorability);
            Debug.Log($"[StateManager] Favorability for {npcId} modified by {amount}. New value: {npcState.favorability}");
        }

        public void SetFavorability(string npcId, int value)
        {
            var state = GetCurrentState();
            if (state == null) return;

            if (!state.npcStates.ContainsKey(npcId))
            {
                state.npcStates[npcId] = new NPCState { npcId = npcId };
            }

            var npcState = state.npcStates[npcId];
            npcState.favorability = Mathf.Clamp(value, -100, 100);
            npcState.favorabilityLevel = CalculateFavorabilityLevel(npcState.favorability);

            OnFavorabilityChanged?.Invoke(npcId, npcState.favorability);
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
            if (state == null) return;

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
            factionState.reputation = Mathf.Clamp(factionState.reputation + amount, -1000, 1000);
            factionState.reputationLevel = CalculateReputationLevel(factionState.reputation);

            OnReputationChanged?.Invoke(factionId, factionState.reputation);
            Debug.Log($"[StateManager] Reputation for {factionId} modified by {amount}. New value: {factionState.reputation}");
        }

        public void SetReputation(string factionId, int value)
        {
            var state = GetCurrentState();
            if (state == null) return;

            if (!state.factionStates.ContainsKey(factionId))
            {
                state.factionStates[factionId] = new FactionState { factionId = factionId };
            }

            var factionState = state.factionStates[factionId];
            factionState.reputation = Mathf.Clamp(value, -1000, 1000);
            factionState.reputationLevel = CalculateReputationLevel(factionState.reputation);

            OnReputationChanged?.Invoke(factionId, factionState.reputation);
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
            if (state == null) return;

            state.choiceRecords[choiceId] = value;
            OnChoiceRecorded?.Invoke(choiceId);
            Debug.Log($"[StateManager] Choice recorded: {choiceId} = {value}");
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
            if (state == null) return;

            state.customIntValues[key] = value;
            OnCustomIntChanged?.Invoke(key, value);
        }

        public void ModifyCustomInt(string key, int amount)
        {
            var state = GetCurrentState();
            if (state == null) return;

            if (!state.customIntValues.ContainsKey(key))
            {
                state.customIntValues[key] = 0;
            }

            state.customIntValues[key] += amount;
            OnCustomIntChanged?.Invoke(key, state.customIntValues[key]);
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
            if (state == null) return;

            state.customStringValues[key] = value;
            OnCustomStringChanged?.Invoke(key, value);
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
            if (state == null) return;

            state.customBoolValues[key] = value;
            OnCustomBoolChanged?.Invoke(key, value);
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
            if (state == null) return;

            state.currentChapterId = chapterId;
            if (!state.completedChapterIds.Contains(chapterId))
            {
                state.completedChapterIds.Add(chapterId);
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
            if (state == null) return;

            if (!state.unlockedEndingIds.Contains(endingId))
            {
                state.unlockedEndingIds.Add(endingId);
                Debug.Log($"[StateManager] Ending unlocked: {endingId}");
            }
        }

        public bool EvaluateCondition(ConditionData condition)
        {
            if (condition == null) return true;

            bool result = false;

            switch (condition.conditionType)
            {
                case ConditionType.TaskStatus:
                    result = TaskManager.Instance?.IsTaskInStatus(condition.targetId, (TaskStatus)condition.intValue) ?? false;
                    break;

                case ConditionType.HasItem:
                    result = InventoryManager.Instance?.HasItem(condition.targetId, condition.intValue) ?? false;
                    break;

                case ConditionType.HasClue:
                    result = ClueManager.Instance?.HasClue(condition.targetId) ?? false;
                    break;

                case ConditionType.NPCFavorability:
                    int favorability = GetFavorability(condition.targetId);
                    result = favorability >= condition.intValue;
                    break;

                case ConditionType.FactionReputation:
                    int reputation = GetReputation(condition.targetId);
                    result = reputation >= condition.intValue;
                    break;

                case ConditionType.ChapterProgress:
                    result = HasCompletedChapter(condition.targetId);
                    break;

                case ConditionType.ChoiceMade:
                    result = HasMadeChoice(condition.targetId);
                    break;

                case ConditionType.Custom:
                    result = EvaluateCustomCondition(condition);
                    break;

                default:
                    result = true;
                    break;
            }

            return condition.invertCondition ? !result : result;
        }

        public bool EvaluateAllConditions(List<ConditionData> conditions)
        {
            if (conditions == null || conditions.Count == 0)
                return true;

            foreach (var condition in conditions)
            {
                if (!EvaluateCondition(condition))
                    return false;
            }
            return true;
        }

        private bool EvaluateCustomCondition(ConditionData condition)
        {
            if (string.IsNullOrEmpty(condition.customLogicId))
                return condition.boolValue;

            switch (condition.customLogicId.ToLower())
            {
                case "check_custom_int":
                    return GetCustomInt(condition.stringValue) >= condition.intValue;

                case "check_custom_bool":
                    return GetCustomBool(condition.stringValue) == condition.boolValue;

                case "check_custom_string":
                    return GetCustomString(condition.stringValue) == condition.targetId;

                default:
                    return condition.boolValue;
            }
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
    }
}
