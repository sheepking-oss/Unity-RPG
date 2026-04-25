using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Managers
{
    public class ChapterManager : MonoBehaviour
    {
        public static ChapterManager Instance { get; private set; }

        public event System.Action<string, string> OnChapterChanging;
        public event System.Action<string> OnChapterChanged;
        public event System.Action<string> OnChapterCompleted;

        public string CurrentChapterId
        {
            get
            {
                var state = SaveManager.Instance?.CurrentGameState;
                return state?.currentChapterId;
            }
        }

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

        public bool CanAdvanceToChapter(string chapterId)
        {
            var chapterData = DataManager.Instance?.GetChapterData(chapterId);
            if (chapterData == null)
                return false;

            return StateManager.Instance.EvaluateAllConditions(chapterData.unlockConditions);
        }

        public bool AdvanceToChapter(string chapterId)
        {
            var chapterData = DataManager.Instance?.GetChapterData(chapterId);
            if (chapterData == null)
            {
                Debug.LogError($"[ChapterManager] Chapter not found: {chapterId}");
                return false;
            }

            if (!CanAdvanceToChapter(chapterId))
            {
                Debug.LogWarning($"[ChapterManager] Cannot advance to chapter: conditions not met - {chapterId}");
                return false;
            }

            string oldChapterId = CurrentChapterId;
            OnChapterChanging?.Invoke(oldChapterId, chapterId);

            if (chapterData.onEnterActions != null && chapterData.onEnterActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(chapterData.onEnterActions);
            }

            StateManager.Instance?.SetCurrentChapterId(chapterId);

            OnChapterChanged?.Invoke(chapterId);
            Debug.Log($"[ChapterManager] Advanced to chapter: {chapterId}");

            return true;
        }

        public bool CompleteCurrentChapter()
        {
            var currentChapterId = CurrentChapterId;
            if (string.IsNullOrEmpty(currentChapterId))
                return false;

            var chapterData = DataManager.Instance?.GetChapterData(currentChapterId);
            if (chapterData == null)
                return false;

            if (chapterData.onCompleteActions != null && chapterData.onCompleteActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(chapterData.onCompleteActions);
            }

            OnChapterCompleted?.Invoke(currentChapterId);
            Debug.Log($"[ChapterManager] Chapter completed: {currentChapterId}");

            if (!string.IsNullOrEmpty(chapterData.nextChapterId))
            {
                return AdvanceToChapter(chapterData.nextChapterId);
            }

            return true;
        }

        public ChapterData GetCurrentChapterData()
        {
            var currentId = CurrentChapterId;
            if (string.IsNullOrEmpty(currentId))
                return null;

            return DataManager.Instance?.GetChapterData(currentId);
        }

        public List<ChapterData> GetAvailableChapters()
        {
            var list = new List<ChapterData>();
            var allChapters = DataManager.Instance?.GetAllChapters();

            if (allChapters == null)
                return list;

            foreach (var chapter in allChapters)
            {
                if (CanAdvanceToChapter(chapter.chapterId) || StateManager.Instance.HasCompletedChapter(chapter.chapterId))
                {
                    list.Add(chapter);
                }
            }

            list.Sort((a, b) => a.chapterOrder.CompareTo(b.chapterOrder));
            return list;
        }

        public List<ChapterData> GetCompletedChapters()
        {
            var list = new List<ChapterData>();
            var allChapters = DataManager.Instance?.GetAllChapters();

            if (allChapters == null)
                return list;

            foreach (var chapter in allChapters)
            {
                if (StateManager.Instance.HasCompletedChapter(chapter.chapterId))
                {
                    list.Add(chapter);
                }
            }

            list.Sort((a, b) => a.chapterOrder.CompareTo(b.chapterOrder));
            return list;
        }

        public List<string> GetAvailableTasksForCurrentChapter()
        {
            var list = new List<string>();
            var chapterData = GetCurrentChapterData();

            if (chapterData == null)
                return list;

            foreach (var taskId in chapterData.availableTaskIds)
            {
                if (TaskManager.Instance?.CanStartTask(taskId) ?? false)
                {
                    list.Add(taskId);
                }
            }

            return list;
        }

        public List<string> GetAvailableNPCsForCurrentChapter()
        {
            var chapterData = GetCurrentChapterData();

            if (chapterData == null)
                return new List<string>();

            return new List<string>(chapterData.availableNPCIds);
        }
    }
}
