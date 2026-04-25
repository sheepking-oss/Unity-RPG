using UnityEngine;
using RPG.Core;
using RPG.Managers;
using System.Collections.Generic;
using System.Text;

namespace RPG.Core
{
    public class ConditionEvaluationEngine
    {
        private static ConditionEvaluationEngine _instance;
        public static ConditionEvaluationEngine Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new ConditionEvaluationEngine();
                }
                return _instance;
            }
        }

        public bool EnableDebugLogging = true;
        public int EvaluationDepth = 0;

        private readonly StringBuilder _logBuilder = new StringBuilder();
        private readonly Dictionary<string, ConditionResultCache> _resultCache = new Dictionary<string, ConditionResultCache>();
        private float _cacheExpireTime = 1.0f;
        private float _lastCacheClearTime;

        private const string LOG_PREFIX = "[ConditionEngine]";

        public struct EvaluationResult
        {
            public bool Success;
            public string FailureReason;
            public string ConditionId;
            public ConditionType ConditionType;
            public int EvaluationOrder;

            public static EvaluationResult Pass(string conditionId, ConditionType type, int order)
            {
                return new EvaluationResult
                {
                    Success = true,
                    ConditionId = conditionId,
                    ConditionType = type,
                    EvaluationOrder = order
                };
            }

            public static EvaluationResult Fail(string conditionId, ConditionType type, int order, string reason)
            {
                return new EvaluationResult
                {
                    Success = false,
                    ConditionId = conditionId,
                    ConditionType = type,
                    EvaluationOrder = order,
                    FailureReason = reason
                };
            }
        }

        private class ConditionResultCache
        {
            public bool Result;
            public float Timestamp;
            public string FailureReason;
        }

        public delegate void ConditionEvaluatedHandler(EvaluationResult result);
        public event ConditionEvaluatedHandler OnConditionEvaluated;

        public void ClearCache()
        {
            _resultCache.Clear();
            _lastCacheClearTime = Time.unscaledTime;
        }

        public bool EvaluateConditionGroup(ConditionGroupData group, out List<EvaluationResult> results)
        {
            results = new List<EvaluationResult>();
            if (group == null)
            {
                LogDebug("Condition group is null, returning true by default");
                return true;
            }

            EvaluationDepth++;
            _logBuilder.Clear();
            _logBuilder.AppendLine($"{LOG_PREFIX} Evaluating group: {group.groupName ?? group.groupId}");
            _logBuilder.AppendLine($"  LogicType: {group.logicType}, Invert: {group.invertResult}");
            _logBuilder.AppendLine($"  Conditions: {group.conditions?.Count ?? 0}, SubGroups: {group.subGroups?.Count ?? 0}");

            bool finalResult = false;
            int evalOrder = 0;

            switch (group.logicType)
            {
                case ConditionLogicType.AllTrue:
                    finalResult = EvaluateAllTrue(group, ref evalOrder, results);
                    break;

                case ConditionLogicType.AnyTrue:
                    finalResult = EvaluateAnyTrue(group, ref evalOrder, results);
                    break;

                case ConditionLogicType.Custom:
                    LogWarning("Custom logic type not fully implemented, falling back to AllTrue");
                    finalResult = EvaluateAllTrue(group, ref evalOrder, results);
                    break;
            }

            if (group.invertResult)
            {
                finalResult = !finalResult;
                _logBuilder.AppendLine($"  Inverted result: {finalResult}");
            }

            _logBuilder.AppendLine($"  Final result: {finalResult}");
            LogDebug(_logBuilder.ToString());

            EvaluationDepth--;
            return finalResult;
        }

        private bool EvaluateAllTrue(ConditionGroupData group, ref int evalOrder, List<EvaluationResult> results)
        {
            if (group.conditions != null)
            {
                foreach (var condition in group.conditions)
                {
                    evalOrder++;
                    var result = EvaluateSingleCondition(condition, evalOrder);
                    results.Add(result);
                    OnConditionEvaluated?.Invoke(result);

                    if (!result.Success)
                    {
                        _logBuilder.AppendLine($"  AllTrue: Failed at condition #{evalOrder} ({result.ConditionType})");
                        _logBuilder.AppendLine($"    Reason: {result.FailureReason}");
                        return false;
                    }
                }
            }

            if (group.subGroups != null)
            {
                foreach (var subGroup in group.subGroups)
                {
                    var subResults = new List<EvaluationResult>();
                    bool subResult = EvaluateConditionGroup(subGroup, out subResults);
                    results.AddRange(subResults);

                    if (!subResult)
                    {
                        _logBuilder.AppendLine($"  AllTrue: Sub-group failed: {subGroup.groupName ?? subGroup.groupId}");
                        return false;
                    }
                }
            }

            return true;
        }

        private bool EvaluateAnyTrue(ConditionGroupData group, ref int evalOrder, List<EvaluationResult> results)
        {
            bool anyPassed = false;

            if (group.conditions != null)
            {
                foreach (var condition in group.conditions)
                {
                    evalOrder++;
                    var result = EvaluateSingleCondition(condition, evalOrder);
                    results.Add(result);
                    OnConditionEvaluated?.Invoke(result);

                    if (result.Success)
                    {
                        anyPassed = true;
                        _logBuilder.AppendLine($"  AnyTrue: Passed at condition #{evalOrder} ({result.ConditionType})");
                    }
                }
            }

            if (group.subGroups != null)
            {
                foreach (var subGroup in group.subGroups)
                {
                    var subResults = new List<EvaluationResult>();
                    bool subResult = EvaluateConditionGroup(subGroup, out subResults);
                    results.AddRange(subResults);

                    if (subResult)
                    {
                        anyPassed = true;
                        _logBuilder.AppendLine($"  AnyTrue: Sub-group passed: {subGroup.groupName ?? subGroup.groupId}");
                    }
                }
            }

            return anyPassed;
        }

        public EvaluationResult EvaluateSingleCondition(ConditionData condition, int order)
        {
            if (condition == null)
            {
                return EvaluationResult.Pass("null", ConditionType.Custom, order);
            }

            string cacheKey = BuildCacheKey(condition);
            if (_resultCache.TryGetValue(cacheKey, out var cached) && 
                Time.unscaledTime - cached.Timestamp < _cacheExpireTime)
            {
                if (cached.Result)
                    return EvaluationResult.Pass(cacheKey, condition.conditionType, order);
                else
                    return EvaluationResult.Fail(cacheKey, condition.conditionType, order, cached.FailureReason);
            }

            EvaluationResult result;
            var gameState = SaveManager.Instance?.CurrentGameState;

            if (gameState == null)
            {
                result = EvaluationResult.Fail(
                    cacheKey, 
                    condition.conditionType, 
                    order, 
                    "Game state is null (no active save)"
                );
                CacheResult(cacheKey, result);
                return result;
            }

            switch (condition.conditionType)
            {
                case ConditionType.TaskStatus:
                    result = EvaluateTaskStatusCondition(condition, order);
                    break;

                case ConditionType.HasItem:
                    result = EvaluateHasItemCondition(condition, order);
                    break;

                case ConditionType.HasClue:
                    result = EvaluateHasClueCondition(condition, order);
                    break;

                case ConditionType.NPCFavorability:
                    result = EvaluateFavorabilityCondition(condition, order);
                    break;

                case ConditionType.FactionReputation:
                    result = EvaluateReputationCondition(condition, order);
                    break;

                case ConditionType.ChapterProgress:
                    result = EvaluateChapterProgressCondition(condition, order);
                    break;

                case ConditionType.ChoiceMade:
                    result = EvaluateChoiceMadeCondition(condition, order);
                    break;

                case ConditionType.Custom:
                    result = EvaluateCustomCondition(condition, order);
                    break;

                default:
                    result = EvaluationResult.Pass(cacheKey, condition.conditionType, order);
                    break;
            }

            if (condition.invertCondition)
            {
                result = new EvaluationResult
                {
                    Success = !result.Success,
                    ConditionId = result.ConditionId,
                    ConditionType = result.ConditionType,
                    EvaluationOrder = result.EvaluationOrder,
                    FailureReason = result.Success ? "Inverted: was true, now false" : $"Inverted: {result.FailureReason}"
                };
            }

            CacheResult(cacheKey, result);
            return result;
        }

        private EvaluationResult EvaluateTaskStatusCondition(ConditionData condition, int order)
        {
            string cacheKey = BuildCacheKey(condition);
            string taskId = condition.targetId;
            TaskStatus targetStatus = (TaskStatus)condition.intValue;

            if (string.IsNullOrEmpty(taskId))
            {
                return EvaluationResult.Fail(cacheKey, ConditionType.TaskStatus, order, "Task ID is empty");
            }

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
            {
                return EvaluationResult.Fail(
                    cacheKey, 
                    ConditionType.TaskStatus, 
                    order, 
                    $"Task data not found: {taskId}"
                );
            }

            TaskStatus currentStatus = TaskStatus.Locked;
            var gameState = SaveManager.Instance.CurrentGameState;

            if (gameState.taskStates.TryGetValue(taskId, out var taskState))
            {
                currentStatus = taskState.status;
            }
            else
            {
                var taskManager = TaskManager.Instance;
                if (taskManager != null)
                {
                    currentStatus = taskManager.GetTaskStatus(taskId);
                }
            }

            if (currentStatus == targetStatus)
            {
                return EvaluationResult.Pass(cacheKey, ConditionType.TaskStatus, order);
            }

            return EvaluationResult.Fail(
                cacheKey, 
                ConditionType.TaskStatus, 
                order, 
                $"Task '{taskId}' status: {currentStatus}, expected: {targetStatus}"
            );
        }

        private EvaluationResult EvaluateHasItemCondition(ConditionData condition, int order)
        {
            string cacheKey = BuildCacheKey(condition);
            string itemId = condition.targetId;
            int requiredCount = condition.intValue;

            if (string.IsNullOrEmpty(itemId))
            {
                return EvaluationResult.Fail(cacheKey, ConditionType.HasItem, order, "Item ID is empty");
            }

            var inventoryManager = InventoryManager.Instance;
            if (inventoryManager == null)
            {
                return EvaluationResult.Fail(
                    cacheKey, 
                    ConditionType.HasItem, 
                    order, 
                    "InventoryManager is null"
                );
            }

            int currentCount = inventoryManager.GetItemCount(itemId);

            if (currentCount >= requiredCount)
            {
                return EvaluationResult.Pass(cacheKey, ConditionType.HasItem, order);
            }

            return EvaluationResult.Fail(
                cacheKey, 
                ConditionType.HasItem, 
                order, 
                $"Item '{itemId}': have {currentCount}, need {requiredCount}"
            );
        }

        private EvaluationResult EvaluateHasClueCondition(ConditionData condition, int order)
        {
            string cacheKey = BuildCacheKey(condition);
            string clueId = condition.targetId;

            if (string.IsNullOrEmpty(clueId))
            {
                return EvaluationResult.Fail(cacheKey, ConditionType.HasClue, order, "Clue ID is empty");
            }

            var clueManager = ClueManager.Instance;
            if (clueManager == null)
            {
                return EvaluationResult.Fail(
                    cacheKey, 
                    ConditionType.HasClue, 
                    order, 
                    "ClueManager is null"
                );
            }

            bool hasClue = clueManager.HasClue(clueId);

            if (hasClue)
            {
                return EvaluationResult.Pass(cacheKey, ConditionType.HasClue, order);
            }

            return EvaluationResult.Fail(
                cacheKey, 
                ConditionType.HasClue, 
                order, 
                $"Clue not collected: {clueId}"
            );
        }

        private EvaluationResult EvaluateFavorabilityCondition(ConditionData condition, int order)
        {
            string cacheKey = BuildCacheKey(condition);
            string npcId = condition.targetId;
            int requiredFavorability = condition.intValue;

            if (string.IsNullOrEmpty(npcId))
            {
                return EvaluationResult.Fail(cacheKey, ConditionType.NPCFavorability, order, "NPC ID is empty");
            }

            var stateManager = StateManager.Instance;
            if (stateManager == null)
            {
                return EvaluationResult.Fail(
                    cacheKey, 
                    ConditionType.NPCFavorability, 
                    order, 
                    "StateManager is null"
                );
            }

            int currentFavorability = stateManager.GetFavorability(npcId);

            if (currentFavorability >= requiredFavorability)
            {
                return EvaluationResult.Pass(cacheKey, ConditionType.NPCFavorability, order);
            }

            return EvaluationResult.Fail(
                cacheKey, 
                ConditionType.NPCFavorability, 
                order, 
                $"NPC '{npcId}' favorability: {currentFavorability}, need >= {requiredFavorability}"
            );
        }

        private EvaluationResult EvaluateReputationCondition(ConditionData condition, int order)
        {
            string cacheKey = BuildCacheKey(condition);
            string factionId = condition.targetId;
            int requiredReputation = condition.intValue;

            if (string.IsNullOrEmpty(factionId))
            {
                return EvaluationResult.Fail(cacheKey, ConditionType.FactionReputation, order, "Faction ID is empty");
            }

            var stateManager = StateManager.Instance;
            if (stateManager == null)
            {
                return EvaluationResult.Fail(
                    cacheKey, 
                    ConditionType.FactionReputation, 
                    order, 
                    "StateManager is null"
                );
            }

            int currentReputation = stateManager.GetReputation(factionId);

            if (currentReputation >= requiredReputation)
            {
                return EvaluationResult.Pass(cacheKey, ConditionType.FactionReputation, order);
            }

            return EvaluationResult.Fail(
                cacheKey, 
                ConditionType.FactionReputation, 
                order, 
                $"Faction '{factionId}' reputation: {currentReputation}, need >= {requiredReputation}"
            );
        }

        private EvaluationResult EvaluateChapterProgressCondition(ConditionData condition, int order)
        {
            string cacheKey = BuildCacheKey(condition);
            string chapterId = condition.targetId;

            if (string.IsNullOrEmpty(chapterId))
            {
                return EvaluationResult.Fail(cacheKey, ConditionType.ChapterProgress, order, "Chapter ID is empty");
            }

            var stateManager = StateManager.Instance;
            if (stateManager == null)
            {
                return EvaluationResult.Fail(
                    cacheKey, 
                    ConditionType.ChapterProgress, 
                    order, 
                    "StateManager is null"
                );
            }

            bool hasCompleted = stateManager.HasCompletedChapter(chapterId);

            if (hasCompleted)
            {
                return EvaluationResult.Pass(cacheKey, ConditionType.ChapterProgress, order);
            }

            return EvaluationResult.Fail(
                cacheKey, 
                ConditionType.ChapterProgress, 
                order, 
                $"Chapter not completed: {chapterId}"
            );
        }

        private EvaluationResult EvaluateChoiceMadeCondition(ConditionData condition, int order)
        {
            string cacheKey = BuildCacheKey(condition);
            string choiceId = condition.targetId;

            if (string.IsNullOrEmpty(choiceId))
            {
                return EvaluationResult.Fail(cacheKey, ConditionType.ChoiceMade, order, "Choice ID is empty");
            }

            var stateManager = StateManager.Instance;
            if (stateManager == null)
            {
                return EvaluationResult.Fail(
                    cacheKey, 
                    ConditionType.ChoiceMade, 
                    order, 
                    "StateManager is null"
                );
            }

            bool hasMadeChoice = stateManager.HasMadeChoice(choiceId);

            if (hasMadeChoice)
            {
                return EvaluationResult.Pass(cacheKey, ConditionType.ChoiceMade, order);
            }

            return EvaluationResult.Fail(
                cacheKey, 
                ConditionType.ChoiceMade, 
                order, 
                $"Choice not made: {choiceId}"
            );
        }

        private EvaluationResult EvaluateCustomCondition(ConditionData condition, int order)
        {
            string cacheKey = BuildCacheKey(condition);
            var stateManager = StateManager.Instance;

            if (string.IsNullOrEmpty(condition.customLogicId))
            {
                if (condition.boolValue)
                {
                    return EvaluationResult.Pass(cacheKey, ConditionType.Custom, order);
                }
                return EvaluationResult.Fail(cacheKey, ConditionType.Custom, order, "Custom condition boolValue is false");
            }

            if (stateManager == null)
            {
                return EvaluationResult.Fail(
                    cacheKey, 
                    ConditionType.Custom, 
                    order, 
                    "StateManager is null for custom condition"
                );
            }

            switch (condition.customLogicId.ToLower())
            {
                case "check_custom_int":
                    int intValue = stateManager.GetCustomInt(condition.stringValue);
                    if (intValue >= condition.intValue)
                    {
                        return EvaluationResult.Pass(cacheKey, ConditionType.Custom, order);
                    }
                    return EvaluationResult.Fail(
                        cacheKey, 
                        ConditionType.Custom, 
                        order, 
                        $"Custom int '{condition.stringValue}': {intValue} < {condition.intValue}"
                    );

                case "check_custom_bool":
                    bool boolValue = stateManager.GetCustomBool(condition.stringValue);
                    if (boolValue == condition.boolValue)
                    {
                        return EvaluationResult.Pass(cacheKey, ConditionType.Custom, order);
                    }
                    return EvaluationResult.Fail(
                        cacheKey, 
                        ConditionType.Custom, 
                        order, 
                        $"Custom bool '{condition.stringValue}': {boolValue} != {condition.boolValue}"
                    );

                case "check_custom_string":
                    string strValue = stateManager.GetCustomString(condition.stringValue);
                    if (strValue == condition.targetId)
                    {
                        return EvaluationResult.Pass(cacheKey, ConditionType.Custom, order);
                    }
                    return EvaluationResult.Fail(
                        cacheKey, 
                        ConditionType.Custom, 
                        order, 
                        $"Custom string '{condition.stringValue}': '{strValue}' != '{condition.targetId}'"
                    );

                default:
                    if (condition.boolValue)
                    {
                        return EvaluationResult.Pass(cacheKey, ConditionType.Custom, order);
                    }
                    return EvaluationResult.Fail(
                        cacheKey, 
                        ConditionType.Custom, 
                        order, 
                        $"Unknown custom logic: {condition.customLogicId}"
                    );
            }
        }

        private string BuildCacheKey(ConditionData condition)
        {
            return $"{condition.conditionType}_{condition.targetId}_{condition.intValue}_{condition.stringValue}_{condition.boolValue}";
        }

        private void CacheResult(string key, EvaluationResult result)
        {
            _resultCache[key] = new ConditionResultCache
            {
                Result = result.Success,
                Timestamp = Time.unscaledTime,
                FailureReason = result.FailureReason
            };
        }

        private void LogDebug(string message)
        {
            if (EnableDebugLogging)
            {
                Debug.Log($"{LOG_PREFIX} {new string(' ', EvaluationDepth * 2)}{message}");
            }
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"{LOG_PREFIX} {message}");
        }
    }
}
