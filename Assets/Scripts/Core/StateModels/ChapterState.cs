using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class ChapterState
    {
        public string chapterId;
        public bool isInitialized;
        public DateTime enterTime;
        public DateTime? leaveTime;
        public int playTimeInChapter;

        public Dictionary<string, TaskState> chapterTaskStates;
        public Dictionary<string, ClueState> chapterClueStates;
        public Dictionary<string, bool> chapterChoiceRecords;
        public Dictionary<string, DialogueHistoryEntry> chapterDialogueHistory;
        public List<TaskHistoryEntry> chapterTaskHistory;
        public int chapterTaskCompletionCounter;

        public Dictionary<string, int> chapterCustomIntValues;
        public Dictionary<string, string> chapterCustomStringValues;
        public Dictionary<string, bool> chapterCustomBoolValues;

        public ChapterState()
        {
            chapterTaskStates = new Dictionary<string, TaskState>();
            chapterClueStates = new Dictionary<string, ClueState>();
            chapterChoiceRecords = new Dictionary<string, bool>();
            chapterDialogueHistory = new Dictionary<string, DialogueHistoryEntry>();
            chapterTaskHistory = new List<TaskHistoryEntry>();
            chapterTaskCompletionCounter = 0;
            chapterCustomIntValues = new Dictionary<string, int>();
            chapterCustomStringValues = new Dictionary<string, string>();
            chapterCustomBoolValues = new Dictionary<string, bool>();
        }

        public ChapterState(string chapterId) : this()
        {
            this.chapterId = chapterId;
            this.isInitialized = true;
            this.enterTime = DateTime.Now;
        }

        public void MergeFrom(ChapterState other)
        {
            if (other == null)
                return;

            foreach (var kvp in other.chapterTaskStates)
            {
                chapterTaskStates[kvp.Key] = kvp.Value;
            }

            foreach (var kvp in other.chapterClueStates)
            {
                chapterClueStates[kvp.Key] = kvp.Value;
            }

            foreach (var kvp in other.chapterChoiceRecords)
            {
                chapterChoiceRecords[kvp.Key] = kvp.Value;
            }

            foreach (var kvp in other.chapterDialogueHistory)
            {
                chapterDialogueHistory[kvp.Key] = kvp.Value;
            }

            foreach (var entry in other.chapterTaskHistory)
            {
                chapterTaskHistory.Add(entry);
            }

            chapterTaskCompletionCounter = Math.Max(chapterTaskCompletionCounter, other.chapterTaskCompletionCounter);

            foreach (var kvp in other.chapterCustomIntValues)
            {
                chapterCustomIntValues[kvp.Key] = kvp.Value;
            }

            foreach (var kvp in other.chapterCustomStringValues)
            {
                chapterCustomStringValues[kvp.Key] = kvp.Value;
            }

            foreach (var kvp in other.chapterCustomBoolValues)
            {
                chapterCustomBoolValues[kvp.Key] = kvp.Value;
            }
        }

        public void Clear()
        {
            chapterTaskStates.Clear();
            chapterClueStates.Clear();
            chapterChoiceRecords.Clear();
            chapterDialogueHistory.Clear();
            chapterTaskHistory.Clear();
            chapterTaskCompletionCounter = 0;
            chapterCustomIntValues.Clear();
            chapterCustomStringValues.Clear();
            chapterCustomBoolValues.Clear();
        }
    }
}
