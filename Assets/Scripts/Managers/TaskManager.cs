using UnityEngine;
using RPG.Core;
using System.Collections.Generic;
using System.Text;

namespace RPG.Managers
{
    public class TaskManager : MonoBehaviour
    {
        public static TaskManager Instance { get; private set; }

        public event System.Action<string, TaskStatus> OnTaskStatusChanged;
        public event System.Action<string, string> OnTaskObjectiveUpdated;
        public event System.Action<string> OnTaskStarted;
        public event System.Action<string> OnTaskCompleted;
        public event System.Action<string> OnTaskFailed;

        [Header("Debug Settings")]
        [SerializeField]
        private bool enableTaskLogging = true;
        [SerializeField]
        private bool enableDetailedLogging = false;

        [Header("Task Settings")]
        [SerializeField]
        private bool useChapterScopedTasks = true;

        private StringBuilder _logBuilder = new StringBuilder();
        private const string LOG_PREFIX = "[TaskManager]";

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

        private ChapterState GetCurrentChapterState()
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            return gameState?.CurrentChapterState;
        }

        private Dictionary<string, TaskState> GetTaskStates()
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null)
            {
                var gameState = SaveManager.Instance?.CurrentGameState;
                return gameState?.taskStates;
            }

            if (useChapterScopedTasks)
            {
                if (chapterState.chapterTaskStates == null)
                {
                    chapterState.chapterTaskStates = new Dictionary<string, TaskState>();
                }
                return chapterState.chapterTaskStates;
            }

            return SaveManager.Instance?.CurrentGameState?.taskStates;
        }

        public bool CanStartTask(string taskId)
        {
            if (string.IsNullOrEmpty(taskId))
            {
                LogWarning("Cannot check task: taskId is empty");
                return false;
            }

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
            {
                LogWarning($"Cannot check task: task data not found - {taskId}");
                return false;
            }

            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
            {
                LogWarning("Cannot check task: no active game state");
                return false;
            }

            var taskStates = GetTaskStates();
            if (taskStates == null)
            {
                LogWarning("Cannot check task: no task states available");
                return false;
            }

            if (taskStates.TryGetValue(taskId, out var taskState))
            {
                if (taskState.status == TaskStatus.InProgress)
                {
                    if (enableDetailedLogging)
                    {
                        LogDebug($"Task '{taskId}' is already in progress, cannot start again");
                    }
                    return false;
                }

                if (taskState.status == TaskStatus.Completed && !taskData.isRepeatable)
                {
                    if (enableDetailedLogging)
                    {
                        LogDebug($"Task '{taskId}' is completed and not repeatable, cannot start again");
                    }
                    return false;
                }
            }

            foreach (var prereqId in taskData.prerequisiteTaskIds)
            {
                if (!IsTaskCompleted(prereqId))
                {
                    if (enableDetailedLogging)
                    {
                        LogDebug($"Task '{taskId}' prerequisite not met: {prereqId}");
                    }
                    return false;
                }
            }

            bool conditionsMet = StateManager.Instance.EvaluateAllConditions(taskData.unlockConditions);
            if (!conditionsMet)
            {
                if (enableDetailedLogging)
                {
                    LogDebug($"Task '{taskId}' unlock conditions not met");
                }
                return false;
            }

            return true;
        }

        public bool StartTask(string taskId)
        {
            if (!CanStartTask(taskId))
            {
                LogWarning($"Cannot start task: {taskId}");
                return false;
            }

            var taskData = DataManager.Instance.GetTaskData(taskId);
            var gameState = SaveManager.Instance.CurrentGameState;
            var taskStates = GetTaskStates();
            var chapterState = GetCurrentChapterState();

            TaskState taskState;
            if (!taskStates.TryGetValue(taskId, out taskState))
            {
                taskState = new TaskState
                {
                    taskId = taskId,
                    objectiveStates = new Dictionary<string, TaskObjectiveState>()
                };
                taskStates[taskId] = taskState;
            }

            TaskStatus oldStatus = taskState.status;
            taskState.status = TaskStatus.InProgress;
            taskState.startTime = System.DateTime.Now;

            foreach (var objective in taskData.objectives)
            {
                if (!taskState.objectiveStates.ContainsKey(objective.objectiveId))
                {
                    taskState.objectiveStates[objective.objectiveId] = new TaskObjectiveState
                    {
                        objectiveId = objective.objectiveId,
                        currentCount = 0,
                        isCompleted = false
                    };
                }
                else
                {
                    taskState.objectiveStates[objective.objectiveId].isCompleted = false;
                    taskState.objectiveStates[objective.objectiveId].currentCount = 0;
                }
            }

            RecordTaskHistory(chapterState, gameState, taskId, TaskStatus.InProgress, "StartTask");

            if (taskData.onStartActions != null && taskData.onStartActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(taskData.onStartActions);
            }

            OnTaskStatusChanged?.Invoke(taskId, TaskStatus.InProgress);
            OnTaskStarted?.Invoke(taskId);

            if (enableTaskLogging)
            {
                LogDebug($"Task started: '{taskId}' (status: {oldStatus} -> InProgress, scope: {(useChapterScopedTasks ? "Chapter" : "Global")})");
            }

            StateManager.Instance?.ClearConditionCache();

            return true;
        }

        public bool UpdateTaskProgress(string taskId, int amount = 1)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
            {
                LogWarning("Cannot update task progress: no active game state");
                return false;
            }

            var taskStates = GetTaskStates();
            if (taskStates == null)
            {
                LogWarning("Cannot update task progress: no task states available");
                return false;
            }

            if (!taskStates.TryGetValue(taskId, out var taskState))
            {
                LogWarning($"Cannot update task progress: task not found - {taskId}");
                return false;
            }

            if (taskState.status != TaskStatus.InProgress)
            {
                LogWarning($"Cannot update task progress: task not in progress - {taskId} (status: {taskState.status})");
                return false;
            }

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
            {
                LogWarning($"Cannot update task progress: task data not found - {taskId}");
                return false;
            }

            string activeObjectiveId = null;
            foreach (var objective in taskData.objectives)
            {
                if (objective.isOptional)
                    continue;

                var objState = taskState.objectiveStates[objective.objectiveId];
                if (!objState.isCompleted)
                {
                    activeObjectiveId = objective.objectiveId;
                    break;
                }
            }

            if (activeObjectiveId == null)
            {
                LogWarning($"Cannot update task progress: no active objective found - {taskId}");
                return false;
            }

            var activeObjective = taskState.objectiveStates[activeObjectiveId];
            int oldCount = activeObjective.currentCount;
            activeObjective.currentCount += amount;

            var objectiveData = System.Array.Find(taskData.objectives, o => o.objectiveId == activeObjectiveId);
            bool wasCompleted = activeObjective.isCompleted;

            if (objectiveData != null && activeObjective.currentCount >= objectiveData.targetCount)
            {
                activeObjective.isCompleted = true;
            }

            if (enableDetailedLogging)
            {
                LogDebug($"Task '{taskId}' objective '{activeObjectiveId}' progress: {oldCount} -> {activeObjective.currentCount} (target: {objectiveData?.targetCount ?? 0})");
            }

            OnTaskObjectiveUpdated?.Invoke(taskId, activeObjectiveId);

            CheckTaskCompletion(taskId);

            return true;
        }

        public bool UpdateTaskObjectiveProgress(string taskId, string objectiveId, int amount = 1)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
            {
                LogWarning("Cannot update objective progress: no active game state");
                return false;
            }

            var taskStates = GetTaskStates();
            if (taskStates == null)
            {
                LogWarning("Cannot update objective progress: no task states available");
                return false;
            }

            if (!taskStates.TryGetValue(taskId, out var taskState))
            {
                LogWarning($"Cannot update objective progress: task not found - {taskId}");
                return false;
            }

            if (taskState.status != TaskStatus.InProgress)
            {
                LogWarning($"Cannot update objective progress: task not in progress - {taskId}");
                return false;
            }

            if (!taskState.objectiveStates.TryGetValue(objectiveId, out var objectiveState))
            {
                LogWarning($"Cannot update objective progress: objective not found - {objectiveId}");
                return false;
            }

            if (objectiveState.isCompleted)
            {
                if (enableDetailedLogging)
                {
                    LogDebug($"Objective '{objectiveId}' is already completed, skipping update");
                }
                return false;
            }

            int oldCount = objectiveState.currentCount;
            objectiveState.currentCount += amount;

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            bool wasCompleted = objectiveState.isCompleted;

            if (taskData != null)
            {
                var objectiveData = System.Array.Find(taskData.objectives, o => o.objectiveId == objectiveId);
                if (objectiveData != null && objectiveState.currentCount >= objectiveData.targetCount)
                {
                    objectiveState.isCompleted = true;
                    if (enableTaskLogging)
                    {
                        LogDebug($"Task '{taskId}' objective '{objectiveId}' completed!");
                    }
                }
            }

            if (enableDetailedLogging)
            {
                LogDebug($"Task '{taskId}' objective '{objectiveId}' progress: {oldCount} -> {objectiveState.currentCount}");
            }

            OnTaskObjectiveUpdated?.Invoke(taskId, objectiveId);

            CheckTaskCompletion(taskId);

            return true;
        }

        private void CheckTaskCompletion(string taskId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return;

            var taskStates = GetTaskStates();
            if (taskStates == null)
                return;

            if (!taskStates.TryGetValue(taskId, out var taskState))
                return;

            if (taskState.status != TaskStatus.InProgress)
                return;

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
                return;

            bool allRequiredComplete = true;
            int completedCount = 0;
            int totalRequired = 0;

            foreach (var objective in taskData.objectives)
            {
                if (objective.isOptional)
                    continue;

                totalRequired++;

                if (!taskState.objectiveStates.TryGetValue(objective.objectiveId, out var objState))
                {
                    allRequiredComplete = false;
                    break;
                }

                if (!objState.isCompleted)
                {
                    allRequiredComplete = false;
                }
                else
                {
                    completedCount++;
                }
            }

            if (enableDetailedLogging)
            {
                LogDebug($"Task '{taskId}' completion check: {completedCount}/{totalRequired} objectives completed, allComplete={allRequiredComplete}");
            }

            if (allRequiredComplete)
            {
                CompleteTaskInternal(taskId, taskState, taskData, gameState, GetCurrentChapterState());
            }
        }

        public bool CompleteTask(string taskId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
            {
                LogWarning("Cannot complete task: no active game state");
                return false;
            }

            var taskStates = GetTaskStates();
            if (taskStates == null)
            {
                LogWarning("Cannot complete task: no task states available");
                return false;
            }

            if (!taskStates.TryGetValue(taskId, out var taskState))
            {
                LogWarning($"Cannot complete task: task not found - {taskId}");
                return false;
            }

            if (taskState.status == TaskStatus.Completed)
            {
                if (enableDetailedLogging)
                {
                    LogDebug($"Task '{taskId}' is already completed");
                }
                return true;
            }

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
            {
                LogWarning($"Cannot complete task: task data not found - {taskId}");
                return false;
            }

            return CompleteTaskInternal(taskId, taskState, taskData, gameState, GetCurrentChapterState());
        }

        private bool CompleteTaskInternal(string taskId, TaskState taskState, TaskData taskData, GameState gameState, ChapterState chapterState)
        {
            TaskStatus oldStatus = taskState.status;
            taskState.status = TaskStatus.Completed;
            taskState.completeTime = System.DateTime.Now;
            taskState.completionCount++;

            int completionOrder = -1;
            if (useChapterScopedTasks && chapterState != null)
            {
                chapterState.chapterTaskCompletionCounter++;
                completionOrder = chapterState.chapterTaskCompletionCounter;
            }
            else
            {
                gameState.globalTaskCompletionCounter++;
                completionOrder = gameState.globalTaskCompletionCounter;
            }

            RecordTaskHistory(chapterState, gameState, taskId, TaskStatus.Completed, "CompleteTask", completionOrder);

            if (taskData.rewards != null)
            {
                foreach (var reward in taskData.rewards)
                {
                    GiveReward(reward);
                }
            }

            if (taskData.onCompleteActions != null && taskData.onCompleteActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(taskData.onCompleteActions);
            }

            OnTaskStatusChanged?.Invoke(taskId, TaskStatus.Completed);
            OnTaskCompleted?.Invoke(taskId);

            if (enableTaskLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Task completed: '{taskId}'");
                _logBuilder.AppendLine($"  Status: {oldStatus} -> Completed");
                _logBuilder.AppendLine($"  Completion Order: #{completionOrder}");
                _logBuilder.AppendLine($"  Type: {taskData.taskType}");
                _logBuilder.AppendLine($"  Scope: {(useChapterScopedTasks ? "Chapter" : "Global")}");
                LogDebug(_logBuilder.ToString());
            }

            StateManager.Instance?.ClearConditionCache();

            return true;
        }

        public bool FailTask(string taskId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
            {
                LogWarning("Cannot fail task: no active game state");
                return false;
            }

            var taskStates = GetTaskStates();
            if (taskStates == null)
            {
                LogWarning("Cannot fail task: no task states available");
                return false;
            }

            if (!taskStates.TryGetValue(taskId, out var taskState))
            {
                LogWarning($"Cannot fail task: task not found - {taskId}");
                return false;
            }

            if (taskState.status == TaskStatus.Completed || taskState.status == TaskStatus.Failed)
            {
                if (enableDetailedLogging)
                {
                    LogDebug($"Task '{taskId}' is already in a final state: {taskState.status}");
                }
                return false;
            }

            TaskStatus oldStatus = taskState.status;
            var taskData = DataManager.Instance?.GetTaskData(taskId);

            taskState.status = TaskStatus.Failed;
            RecordTaskHistory(GetCurrentChapterState(), gameState, taskId, TaskStatus.Failed, "FailTask");

            if (taskData != null && taskData.onFailActions != null && taskData.onFailActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(taskData.onFailActions);
            }

            OnTaskStatusChanged?.Invoke(taskId, TaskStatus.Failed);
            OnTaskFailed?.Invoke(taskId);

            if (enableTaskLogging)
            {
                LogDebug($"Task failed: '{taskId}' (status: {oldStatus} -> Failed)");
            }

            StateManager.Instance?.ClearConditionCache();

            return true;
        }

        private void RecordTaskHistory(ChapterState chapterState, GameState gameState, string taskId, TaskStatus status, string triggeredBy, int completionOrder = -1)
        {
            var entry = new TaskHistoryEntry
            {
                taskId = taskId,
                status = status,
                statusChangeTime = System.DateTime.Now,
                completionOrder = completionOrder,
                triggeredByAction = triggeredBy
            };

            if (useChapterScopedTasks && chapterState != null)
            {
                if (chapterState.chapterTaskHistory == null)
                {
                    chapterState.chapterTaskHistory = new List<TaskHistoryEntry>();
                }
                chapterState.chapterTaskHistory.Add(entry);
            }
            else
            {
                if (gameState.taskHistory == null)
                {
                    gameState.taskHistory = new List<TaskHistoryEntry>();
                }
                gameState.taskHistory.Add(entry);
            }

            if (enableDetailedLogging)
            {
                LogDebug($"Task history recorded: '{taskId}' -> {status} (triggered by: {triggeredBy})");
            }
        }

        public TaskStatus GetTaskStatus(string taskId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
            {
                if (enableDetailedLogging)
                {
                    LogDebug($"GetTaskStatus: no active game state, returning Locked for '{taskId}'");
                }
                return TaskStatus.Locked;
            }

            var taskStates = GetTaskStates();
            if (taskStates == null)
            {
                return TaskStatus.Locked;
            }

            if (taskStates.TryGetValue(taskId, out var taskState))
            {
                if (enableDetailedLogging)
                {
                    LogDebug($"GetTaskStatus: '{taskId}' is {taskState.status}");
                }
                return taskState.status;
            }

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
            {
                LogWarning($"GetTaskStatus: task data not found - {taskId}");
                return TaskStatus.Locked;
            }

            if (CanStartTask(taskId))
            {
                if (enableDetailedLogging)
                {
                    LogDebug($"GetTaskStatus: '{taskId}' is Available");
                }
                return TaskStatus.Available;
            }

            if (enableDetailedLogging)
            {
                LogDebug($"GetTaskStatus: '{taskId}' is Locked");
            }
            return TaskStatus.Locked;
        }

        public bool IsTaskCompleted(string taskId)
        {
            return GetTaskStatus(taskId) == TaskStatus.Completed;
        }

        public bool IsTaskInProgress(string taskId)
        {
            return GetTaskStatus(taskId) == TaskStatus.InProgress;
        }

        public bool IsTaskInStatus(string taskId, TaskStatus status)
        {
            TaskStatus actualStatus = GetTaskStatus(taskId);
            bool result = actualStatus == status;

            if (enableDetailedLogging)
            {
                LogDebug($"IsTaskInStatus: '{taskId}' expected {status}, actual {actualStatus} -> {result}");
            }

            return result;
        }

        public List<string> GetTasksByStatus(TaskStatus status)
        {
            var list = new List<string>();
            var allTasks = DataManager.Instance?.GetAllTasks();

            if (allTasks == null)
            {
                LogWarning("GetTasksByStatus: no tasks data available");
                return list;
            }

            foreach (var task in allTasks)
            {
                if (GetTaskStatus(task.taskId) == status)
                {
                    list.Add(task.taskId);
                }
            }

            return list;
        }

        public List<TaskData> GetActiveTasks()
        {
            var list = new List<TaskData>();
            var inProgressIds = GetTasksByStatus(TaskStatus.InProgress);

            foreach (var id in inProgressIds)
            {
                var taskData = DataManager.Instance?.GetTaskData(id);
                if (taskData != null)
                    list.Add(taskData);
            }

            return list;
        }

        public List<TaskData> GetAvailableTasks()
        {
            var list = new List<TaskData>();
            var availableIds = GetTasksByStatus(TaskStatus.Available);

            foreach (var id in availableIds)
            {
                var taskData = DataManager.Instance?.GetTaskData(id);
                if (taskData != null)
                    list.Add(taskData);
            }

            return list;
        }

        public int GetTaskCompletionOrder(string taskId)
        {
            return StateManager.Instance?.GetTaskCompletionOrder(taskId) ?? -1;
        }

        public bool WasTaskCompletedBefore(string taskIdA, string taskIdB)
        {
            return StateManager.Instance?.WasTaskCompletedBefore(taskIdA, taskIdB) ?? false;
        }

        public List<string> GetCompletedTasksInOrder(TaskType type)
        {
            return StateManager.Instance?.GetCompletedTasksInOrder(type) ?? new List<string>();
        }

        public void EnableChapterScopedTasks(bool enable)
        {
            useChapterScopedTasks = enable;
            if (enableTaskLogging)
            {
                LogDebug($"Chapter-scoped tasks {(enable ? "enabled" : "disabled")}");
            }
        }

        public void ClearChapterTaskStates()
        {
            var chapterState = GetCurrentChapterState();
            if (chapterState == null)
                return;

            if (chapterState.chapterTaskStates != null)
            {
                chapterState.chapterTaskStates.Clear();
            }

            if (chapterState.chapterTaskHistory != null)
            {
                chapterState.chapterTaskHistory.Clear();
            }

            chapterState.chapterTaskCompletionCounter = 0;

            if (enableTaskLogging)
            {
                LogDebug("Cleared chapter task states");
            }
        }

        private void GiveReward(TaskRewardData reward)
        {
            switch (reward.rewardType)
            {
                case RewardType.Item:
                    bool itemAdded = InventoryManager.Instance?.AddItem(reward.itemId, reward.amount) ?? false;
                    if (enableTaskLogging && itemAdded)
                    {
                        LogDebug($"Reward given: {reward.amount}x '{reward.itemId}'");
                    }
                    break;

                case RewardType.Favorability:
                    StateManager.Instance?.ModifyFavorability(reward.npcId, reward.amount);
                    if (enableTaskLogging)
                    {
                        LogDebug($"Reward given: +{reward.amount} favorability for '{reward.npcId}'");
                    }
                    break;

                case RewardType.Reputation:
                    StateManager.Instance?.ModifyReputation(reward.factionId, reward.amount);
                    if (enableTaskLogging)
                    {
                        LogDebug($"Reward given: +{reward.amount} reputation for '{reward.factionId}'");
                    }
                    break;

                case RewardType.Experience:
                    if (enableTaskLogging)
                    {
                        LogDebug($"Reward given: +{reward.amount} experience");
                    }
                    break;

                case RewardType.Custom:
                    if (enableTaskLogging)
                    {
                        LogDebug($"Reward given: custom reward '{reward.customRewardId}'");
                    }
                    break;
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
