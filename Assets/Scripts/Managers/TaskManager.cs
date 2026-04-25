using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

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

        public bool CanStartTask(string taskId)
        {
            if (string.IsNullOrEmpty(taskId))
                return false;

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
                return false;

            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            if (gameState.taskStates.TryGetValue(taskId, out var taskState))
            {
                if (taskState.status == TaskStatus.InProgress)
                    return false;

                if (taskState.status == TaskStatus.Completed && !taskData.isRepeatable)
                    return false;
            }

            foreach (var prereqId in taskData.prerequisiteTaskIds)
            {
                if (!IsTaskCompleted(prereqId))
                    return false;
            }

            return StateManager.Instance.EvaluateAllConditions(taskData.unlockConditions);
        }

        public bool StartTask(string taskId)
        {
            if (!CanStartTask(taskId))
            {
                Debug.LogWarning($"[TaskManager] Cannot start task: {taskId}");
                return false;
            }

            var taskData = DataManager.Instance.GetTaskData(taskId);
            var gameState = SaveManager.Instance.CurrentGameState;

            TaskState taskState;
            if (!gameState.taskStates.TryGetValue(taskId, out taskState))
            {
                taskState = new TaskState
                {
                    taskId = taskId,
                    objectiveStates = new Dictionary<string, TaskObjectiveState>()
                };
                gameState.taskStates[taskId] = taskState;
            }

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

            if (taskData.onStartActions != null && taskData.onStartActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(taskData.onStartActions);
            }

            OnTaskStatusChanged?.Invoke(taskId, TaskStatus.InProgress);
            OnTaskStarted?.Invoke(taskId);

            Debug.Log($"[TaskManager] Task started: {taskId}");
            return true;
        }

        public bool UpdateTaskProgress(string taskId, int amount = 1)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            if (!gameState.taskStates.TryGetValue(taskId, out var taskState))
                return false;

            if (taskState.status != TaskStatus.InProgress)
                return false;

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
                return false;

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
                return false;

            var activeObjective = taskState.objectiveStates[activeObjectiveId];
            activeObjective.currentCount += amount;

            var objectiveData = System.Array.Find(taskData.objectives, o => o.objectiveId == activeObjectiveId);
            if (objectiveData != null && activeObjective.currentCount >= objectiveData.targetCount)
            {
                activeObjective.isCompleted = true;
            }

            OnTaskObjectiveUpdated?.Invoke(taskId, activeObjectiveId);

            CheckTaskCompletion(taskId);

            return true;
        }

        public bool UpdateTaskObjectiveProgress(string taskId, string objectiveId, int amount = 1)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            if (!gameState.taskStates.TryGetValue(taskId, out var taskState))
                return false;

            if (taskState.status != TaskStatus.InProgress)
                return false;

            if (!taskState.objectiveStates.TryGetValue(objectiveId, out var objectiveState))
                return false;

            if (objectiveState.isCompleted)
                return false;

            objectiveState.currentCount += amount;

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData != null)
            {
                var objectiveData = System.Array.Find(taskData.objectives, o => o.objectiveId == objectiveId);
                if (objectiveData != null && objectiveState.currentCount >= objectiveData.targetCount)
                {
                    objectiveState.isCompleted = true;
                }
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

            if (!gameState.taskStates.TryGetValue(taskId, out var taskState))
                return;

            if (taskState.status != TaskStatus.InProgress)
                return;

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
                return;

            bool allRequiredComplete = true;
            foreach (var objective in taskData.objectives)
            {
                if (objective.isOptional)
                    continue;

                if (!taskState.objectiveStates.TryGetValue(objective.objectiveId, out var objState))
                {
                    allRequiredComplete = false;
                    break;
                }

                if (!objState.isCompleted)
                {
                    allRequiredComplete = false;
                    break;
                }
            }

            if (allRequiredComplete)
            {
                CompleteTaskInternal(taskId, taskState, taskData);
            }
        }

        public bool CompleteTask(string taskId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            if (!gameState.taskStates.TryGetValue(taskId, out var taskState))
                return false;

            if (taskState.status == TaskStatus.Completed)
                return true;

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
                return false;

            return CompleteTaskInternal(taskId, taskState, taskData);
        }

        private bool CompleteTaskInternal(string taskId, TaskState taskState, TaskData taskData)
        {
            taskState.status = TaskStatus.Completed;
            taskState.completeTime = System.DateTime.Now;
            taskState.completionCount++;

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

            Debug.Log($"[TaskManager] Task completed: {taskId}");
            return true;
        }

        public bool FailTask(string taskId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            if (!gameState.taskStates.TryGetValue(taskId, out var taskState))
                return false;

            if (taskState.status == TaskStatus.Completed || taskState.status == TaskStatus.Failed)
                return false;

            var taskData = DataManager.Instance?.GetTaskData(taskId);

            taskState.status = TaskStatus.Failed;

            if (taskData != null && taskData.onFailActions != null && taskData.onFailActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(taskData.onFailActions);
            }

            OnTaskStatusChanged?.Invoke(taskId, TaskStatus.Failed);
            OnTaskFailed?.Invoke(taskId);

            Debug.Log($"[TaskManager] Task failed: {taskId}");
            return true;
        }

        public TaskStatus GetTaskStatus(string taskId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return TaskStatus.Locked;

            if (gameState.taskStates.TryGetValue(taskId, out var taskState))
            {
                return taskState.status;
            }

            var taskData = DataManager.Instance?.GetTaskData(taskId);
            if (taskData == null)
                return TaskStatus.Locked;

            if (CanStartTask(taskId))
                return TaskStatus.Available;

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
            return GetTaskStatus(taskId) == status;
        }

        public List<string> GetTasksByStatus(TaskStatus status)
        {
            var list = new List<string>();
            var allTasks = DataManager.Instance?.GetAllTasks();

            if (allTasks == null)
                return list;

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

        private void GiveReward(TaskRewardData reward)
        {
            switch (reward.rewardType)
            {
                case RewardType.Item:
                    InventoryManager.Instance?.AddItem(reward.itemId, reward.amount);
                    break;

                case RewardType.Favorability:
                    StateManager.Instance?.ModifyFavorability(reward.npcId, reward.amount);
                    break;

                case RewardType.Reputation:
                    StateManager.Instance?.ModifyReputation(reward.factionId, reward.amount);
                    break;

                case RewardType.Experience:
                    Debug.Log($"[TaskManager] Giving experience reward: {reward.amount}");
                    break;

                case RewardType.Custom:
                    Debug.Log($"[TaskManager] Giving custom reward: {reward.customRewardId}");
                    break;
            }
        }
    }
}
