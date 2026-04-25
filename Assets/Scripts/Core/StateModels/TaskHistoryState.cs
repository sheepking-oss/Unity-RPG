using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class TaskHistoryEntry
    {
        public string taskId;
        public TaskStatus status;
        public DateTime statusChangeTime;
        public int completionOrder;
        public string triggeredByAction;
        public string relatedNPCId;
        public string relatedDialogueId;

        public TaskHistoryEntry()
        {
            statusChangeTime = DateTime.Now;
        }
    }

    [Serializable]
    public class TaskProgressHistory
    {
        public string taskId;
        public List<TaskObjectiveProgress> objectiveProgress;
        public DateTime lastUpdateTime;

        public TaskProgressHistory()
        {
            objectiveProgress = new List<TaskObjectiveProgress>();
        }
    }

    [Serializable]
    public class TaskObjectiveProgress
    {
        public string objectiveId;
        public int previousCount;
        public int newCount;
        public DateTime changeTime;
        public string triggeredBy;
    }

    public static class TaskHistoryExtensions
    {
        public static void AddTaskHistoryEntry(this GameState state, TaskHistoryEntry entry)
        {
            if (state.taskHistory == null)
            {
                state.taskHistory = new List<TaskHistoryEntry>();
            }
            state.taskHistory.Add(entry);
        }

        public static int GetTaskCompletionOrder(this GameState state, string taskId)
        {
            if (state.taskHistory == null)
                return -1;

            foreach (var entry in state.taskHistory)
            {
                if (entry.taskId == taskId && entry.status == TaskStatus.Completed)
                {
                    return entry.completionOrder;
                }
            }
            return -1;
        }

        public static int GetCompletedTaskCount(this GameState state, TaskType type)
        {
            if (state.taskHistory == null)
                return 0;

            int count = 0;
            var taskDataCache = new Dictionary<string, TaskData>();

            foreach (var entry in state.taskHistory)
            {
                if (entry.status != TaskStatus.Completed)
                    continue;

                TaskData taskData;
                if (!taskDataCache.TryGetValue(entry.taskId, out taskData))
                {
                    taskData = DataManager.Instance?.GetTaskData(entry.taskId);
                    taskDataCache[entry.taskId] = taskData;
                }

                if (taskData != null && taskData.taskType == type)
                {
                    count++;
                }
            }
            return count;
        }

        public static List<string> GetCompletedTasksInOrder(this GameState state, TaskType type)
        {
            var list = new List<string>();
            if (state.taskHistory == null)
                return list;

            var orderedEntries = new List<TaskHistoryEntry>();
            var taskDataCache = new Dictionary<string, TaskData>();

            foreach (var entry in state.taskHistory)
            {
                if (entry.status != TaskStatus.Completed)
                    continue;

                TaskData taskData;
                if (!taskDataCache.TryGetValue(entry.taskId, out taskData))
                {
                    taskData = DataManager.Instance?.GetTaskData(entry.taskId);
                    taskDataCache[entry.taskId] = taskData;
                }

                if (taskData != null && taskData.taskType == type)
                {
                    orderedEntries.Add(entry);
                }
            }

            orderedEntries.Sort((a, b) => a.completionOrder.CompareTo(b.completionOrder));

            foreach (var entry in orderedEntries)
            {
                if (!list.Contains(entry.taskId))
                {
                    list.Add(entry.taskId);
                }
            }

            return list;
        }

        public static bool WasTaskCompletedBefore(this GameState state, string taskIdA, string taskIdB)
        {
            int orderA = GetTaskCompletionOrder(state, taskIdA);
            int orderB = GetTaskCompletionOrder(state, taskIdB);

            if (orderA < 0 || orderB < 0)
                return false;

            return orderA < orderB;
        }
    }
}
