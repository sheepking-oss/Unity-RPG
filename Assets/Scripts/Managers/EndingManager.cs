using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Managers
{
    public class EndingManager : MonoBehaviour
    {
        public static EndingManager Instance { get; private set; }

        public event System.Action<string> OnEndingUnlocked;
        public event System.Action<string> OnEndingTriggered;

        public EndingData CurrentEnding { get; private set; }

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

        public List<EndingData> GetAvailableEndings()
        {
            var list = new List<EndingData>();
            var allEndings = DataManager.Instance?.GetAllEndings();

            if (allEndings == null)
                return list;

            foreach (var ending in allEndings)
            {
                if (CanTriggerEnding(ending.endingId))
                {
                    list.Add(ending);
                }
            }

            list.Sort((a, b) => a.priority.CompareTo(b.priority));
            return list;
        }

        public List<EndingData> GetUnlockedEndings()
        {
            var list = new List<EndingData>();
            var allEndings = DataManager.Instance?.GetAllEndings();

            if (allEndings == null)
                return list;

            foreach (var ending in allEndings)
            {
                if (StateManager.Instance?.IsEndingUnlocked(ending.endingId) ?? false)
                {
                    list.Add(ending);
                }
            }

            list.Sort((a, b) => a.priority.CompareTo(b.priority));
            return list;
        }

        public bool CanTriggerEnding(string endingId)
        {
            var endingData = DataManager.Instance?.GetEndingData(endingId);
            if (endingData == null)
                return false;

            return StateManager.Instance.EvaluateAllConditions(endingData.unlockConditions);
        }

        public bool TriggerEnding(string endingId)
        {
            var endingData = DataManager.Instance?.GetEndingData(endingId);
            if (endingData == null)
            {
                Debug.LogError($"[EndingManager] Ending not found: {endingId}");
                return false;
            }

            if (!CanTriggerEnding(endingId))
            {
                Debug.LogWarning($"[EndingManager] Cannot trigger ending: conditions not met - {endingId}");
                return false;
            }

            CurrentEnding = endingData;

            if (!StateManager.Instance.IsEndingUnlocked(endingId))
            {
                StateManager.Instance?.UnlockEnding(endingId);
                OnEndingUnlocked?.Invoke(endingId);
            }

            if (endingData.onTriggerActions != null && endingData.onTriggerActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(endingData.onTriggerActions);
            }

            OnEndingTriggered?.Invoke(endingId);
            Debug.Log($"[EndingManager] Ending triggered: {endingId} ({endingData.endingType})");

            return true;
        }

        public bool CheckAndTriggerEnding()
        {
            var availableEndings = GetAvailableEndings();
            if (availableEndings.Count == 0)
                return false;

            var highestPriority = availableEndings[availableEndings.Count - 1];
            return TriggerEnding(highestPriority.endingId);
        }

        public bool TryTriggerTrueEnding()
        {
            var allEndings = DataManager.Instance?.GetAllEndings();
            if (allEndings == null)
                return false;

            foreach (var ending in allEndings)
            {
                if (ending.isTrueEnding && CanTriggerEnding(ending.endingId))
                {
                    return TriggerEnding(ending.endingId);
                }
            }

            return false;
        }

        public List<EndingData> GetEndingsByType(EndingType type)
        {
            var list = new List<EndingData>();
            var allEndings = DataManager.Instance?.GetAllEndings();

            if (allEndings == null)
                return list;

            foreach (var ending in allEndings)
            {
                if (ending.endingType == type)
                {
                    list.Add(ending);
                }
            }

            return list;
        }

        public EndingData GetHighestPriorityAvailableEnding()
        {
            var available = GetAvailableEndings();
            if (available.Count == 0)
                return null;

            available.Sort((a, b) => b.priority.CompareTo(a.priority));
            return available[0];
        }

        public void ClearCurrentEnding()
        {
            CurrentEnding = null;
        }
    }
}
