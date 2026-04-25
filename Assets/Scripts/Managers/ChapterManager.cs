using UnityEngine;
using RPG.Core;
using System.Collections.Generic;
using System.Text;

namespace RPG.Managers
{
    public class ChapterManager : MonoBehaviour
    {
        public static ChapterManager Instance { get; private set; }

        public event System.Action<string, string> OnChapterChanging;
        public event System.Action<string> OnChapterChanged;
        public event System.Action<string> OnChapterCompleted;
        public event System.Action<string> OnChapterStateLoaded;
        public event System.Action<string> OnChapterStateSaved;

        [Header("Debug Settings")]
        [SerializeField]
        private bool enableLogging = true;
        [SerializeField]
        private bool enableDetailedLogging = false;

        [Header("Chapter Settings")]
        [SerializeField]
        private bool enableChapterStateIsolation = true;
        [SerializeField]
        private bool clearCacheOnChapterSwitch = true;

        private StringBuilder _logBuilder = new StringBuilder();
        private const string LOG_PREFIX = "[ChapterManager]";

        public string CurrentChapterId
        {
            get
            {
                var state = SaveManager.Instance?.CurrentGameState;
                return state?.currentChapterId;
            }
        }

        public bool IsChapterStateIsolationEnabled => enableChapterStateIsolation;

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
                Debug.LogError($"{LOG_PREFIX} Chapter not found: {chapterId}");
                return false;
            }

            if (!CanAdvanceToChapter(chapterId))
            {
                Debug.LogWarning($"{LOG_PREFIX} Cannot advance to chapter: conditions not met - {chapterId}");
                return false;
            }

            var chapterStateManager = ChapterStateManager.Instance;
            var oldChapterId = CurrentChapterId;

            OnChapterChanging?.Invoke(oldChapterId, chapterId);

            if (enableChapterStateIsolation && !string.IsNullOrEmpty(oldChapterId))
            {
                if (enableLogging)
                {
                    LogDebug($"Saving state for previous chapter: {oldChapterId}");
                }
                chapterStateManager?.SaveCurrentChapterToGameState();
            }

            if (enableChapterStateIsolation && clearCacheOnChapterSwitch)
            {
                StateManager.Instance?.ClearConditionCache();
            }

            if (enableLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Advancing to chapter:");
                _logBuilder.AppendLine($"  From: {oldChapterId ?? "(none)"}");
                _logBuilder.AppendLine($"  To: {chapterId}");
                _logBuilder.AppendLine($"  Isolation: {enableChapterStateIsolation}");
                LogDebug(_logBuilder.ToString());
            }

            if (chapterStateManager != null)
            {
                bool switched = chapterStateManager.SwitchToChapter(chapterId);
                if (!switched)
                {
                    Debug.LogWarning($"{LOG_PREFIX} ChapterStateManager failed to switch to chapter: {chapterId}");
                }
            }
            else
            {
                StateManager.Instance?.SetCurrentChapterId(chapterId);
            }

            if (chapterData.onEnterActions != null && chapterData.onEnterActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(chapterData.onEnterActions);
            }

            OnChapterChanged?.Invoke(chapterId);
            OnChapterStateLoaded?.Invoke(chapterId);

            if (enableLogging)
            {
                LogDebug($"Successfully advanced to chapter: {chapterId}");
            }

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

            var state = SaveManager.Instance?.CurrentGameState;
            if (state != null && !state.completedChapterIds.Contains(currentChapterId))
            {
                state.completedChapterIds.Add(currentChapterId);
            }

            if (chapterData.onCompleteActions != null && chapterData.onCompleteActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(chapterData.onCompleteActions);
            }

            OnChapterCompleted?.Invoke(currentChapterId);

            if (enableLogging)
            {
                LogDebug($"Chapter completed: {currentChapterId}");
            }

            if (!string.IsNullOrEmpty(chapterData.nextChapterId))
            {
                return AdvanceToChapter(chapterData.nextChapterId);
            }

            return true;
        }

        public bool GoBackToChapter(string chapterId)
        {
            var chapterData = DataManager.Instance?.GetChapterData(chapterId);
            if (chapterData == null)
            {
                Debug.LogError($"{LOG_PREFIX} Chapter not found: {chapterId}");
                return false;
            }

            var state = SaveManager.Instance?.CurrentGameState;
            if (state == null)
            {
                Debug.LogWarning($"{LOG_PREFIX} Cannot go back: no active game state");
                return false;
            }

            bool hasState = state.TryGetChapterState(chapterId, out var chapterState);
            if (!hasState)
            {
                if (enableLogging)
                {
                    LogDebug($"No saved state for chapter {chapterId}, will start fresh");
                }
            }

            var oldChapterId = CurrentChapterId;

            OnChapterChanging?.Invoke(oldChapterId, chapterId);

            if (enableChapterStateIsolation && !string.IsNullOrEmpty(oldChapterId))
            {
                var chapterStateManager = ChapterStateManager.Instance;
                chapterStateManager?.SaveCurrentChapterToGameState();
            }

            if (enableLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Going back to chapter:");
                _logBuilder.AppendLine($"  From: {oldChapterId ?? "(none)"}");
                _logBuilder.AppendLine($"  To: {chapterId}");
                _logBuilder.AppendLine($"  Has saved state: {hasState}");
                LogDebug(_logBuilder.ToString());
            }

            if (enableChapterStateIsolation && clearCacheOnChapterSwitch)
            {
                StateManager.Instance?.ClearConditionCache();
            }

            var csManager = ChapterStateManager.Instance;
            if (csManager != null)
            {
                csManager.SwitchToChapter(chapterId);
            }
            else
            {
                StateManager.Instance?.SetCurrentChapterId(chapterId);
            }

            if (chapterData.onEnterActions != null && chapterData.onEnterActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(chapterData.onEnterActions);
            }

            OnChapterChanged?.Invoke(chapterId);
            OnChapterStateLoaded?.Invoke(chapterId);

            if (enableLogging)
            {
                LogDebug($"Successfully went back to chapter: {chapterId}");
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

        public bool HasChapterState(string chapterId)
        {
            var state = SaveManager.Instance?.CurrentGameState;
            if (state == null)
                return false;

            return state.TryGetChapterState(chapterId, out _);
        }

        public void ClearChapterState(string chapterId)
        {
            var state = SaveManager.Instance?.CurrentGameState;
            if (state == null)
                return;

            state.ClearChapterState(chapterId);

            if (enableLogging)
            {
                LogDebug($"Cleared state for chapter: {chapterId}");
            }
        }

        public void ClearAllChapterStatesExceptCurrent()
        {
            var state = SaveManager.Instance?.CurrentGameState;
            if (state == null)
                return;

            var currentChapterId = CurrentChapterId;
            var chaptersToRemove = new List<string>();

            foreach (var kvp in state.chapterStates)
            {
                if (kvp.Key != currentChapterId)
                {
                    chaptersToRemove.Add(kvp.Key);
                }
            }

            foreach (var chapterId in chaptersToRemove)
            {
                state.chapterStates.Remove(chapterId);
            }

            if (enableLogging)
            {
                LogDebug($"Cleared {chaptersToRemove.Count} chapter states (kept: {currentChapterId})");
            }
        }

        public void SaveCurrentChapterState()
        {
            var chapterStateManager = ChapterStateManager.Instance;
            var currentChapterId = CurrentChapterId;

            if (string.IsNullOrEmpty(currentChapterId))
            {
                LogWarning("Cannot save chapter state: no current chapter");
                return;
            }

            chapterStateManager?.SaveCurrentChapterToGameState();
            OnChapterStateSaved?.Invoke(currentChapterId);

            if (enableLogging)
            {
                LogDebug($"Saved state for chapter: {currentChapterId}");
            }
        }

        public void EnableChapterStateIsolation(bool enable)
        {
            enableChapterStateIsolation = enable;
            if (enableLogging)
            {
                LogDebug($"Chapter state isolation {(enable ? "enabled" : "disabled")}");
            }
        }

        public void EnableCacheClearOnSwitch(bool enable)
        {
            clearCacheOnChapterSwitch = enable;
            if (enableLogging)
            {
                LogDebug($"Cache clear on chapter switch {(enable ? "enabled" : "disabled")}");
            }
        }

        public ChapterState GetCurrentChapterState()
        {
            var state = SaveManager.Instance?.CurrentGameState;
            return state?.CurrentChapterState;
        }

        public ChapterState GetChapterState(string chapterId)
        {
            var state = SaveManager.Instance?.CurrentGameState;
            if (state == null)
                return null;

            state.TryGetChapterState(chapterId, out var chapterState);
            return chapterState;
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
