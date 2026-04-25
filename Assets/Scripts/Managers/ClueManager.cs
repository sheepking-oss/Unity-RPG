using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Managers
{
    public class ClueManager : MonoBehaviour
    {
        public static ClueManager Instance { get; private set; }

        public event System.Action<string> OnClueCollected;
        public event System.Action<string> OnClueRead;
        public event System.Action<string> OnClueRemoved;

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

        public bool CanCollectClue(string clueId)
        {
            var clueData = DataManager.Instance?.GetClueData(clueId);
            if (clueData == null)
                return false;

            if (HasClue(clueId))
                return false;

            foreach (var prereqId in clueData.prerequisiteClueIds)
            {
                if (!HasClue(prereqId))
                    return false;
            }

            return StateManager.Instance.EvaluateAllConditions(clueData.unlockConditions);
        }

        public bool CollectClue(string clueId)
        {
            if (!CanCollectClue(clueId))
            {
                Debug.LogWarning($"[ClueManager] Cannot collect clue: {clueId}");
                return false;
            }

            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            gameState.clueStates[clueId] = new ClueState
            {
                clueId = clueId,
                isCollected = true,
                isRead = false,
                collectTime = System.DateTime.Now,
                viewCount = 0
            };

            OnClueCollected?.Invoke(clueId);
            Debug.Log($"[ClueManager] Clue collected: {clueId}");
            return true;
        }

        public bool HasClue(string clueId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            if (gameState.clueStates.TryGetValue(clueId, out var clueState))
            {
                return clueState.isCollected;
            }
            return false;
        }

        public bool IsClueRead(string clueId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            if (gameState.clueStates.TryGetValue(clueId, out var clueState))
            {
                return clueState.isRead;
            }
            return false;
        }

        public void MarkClueAsRead(string clueId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return;

            if (gameState.clueStates.TryGetValue(clueId, out var clueState))
            {
                clueState.isRead = true;
                clueState.viewCount++;

                OnClueRead?.Invoke(clueId);
            }
        }

        public bool RemoveClue(string clueId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            if (gameState.clueStates.Remove(clueId))
            {
                OnClueRemoved?.Invoke(clueId);
                Debug.Log($"[ClueManager] Clue removed: {clueId}");
                return true;
            }
            return false;
        }

        public List<ClueData> GetAllCollectedClues()
        {
            var list = new List<ClueData>();
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return list;

            foreach (var kvp in gameState.clueStates)
            {
                if (kvp.Value.isCollected)
                {
                    var clueData = DataManager.Instance?.GetClueData(kvp.Key);
                    if (clueData != null)
                    {
                        list.Add(clueData);
                    }
                }
            }

            return list;
        }

        public List<ClueData> GetCollectedCluesByCategory(string categoryId)
        {
            var list = new List<ClueData>();
            var allCollected = GetAllCollectedClues();

            foreach (var clue in allCollected)
            {
                if (clue.clueCategory == categoryId)
                {
                    list.Add(clue);
                }
            }

            return list;
        }

        public List<ClueData> GetUnreadClues()
        {
            var list = new List<ClueData>();
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return list;

            foreach (var kvp in gameState.clueStates)
            {
                if (kvp.Value.isCollected && !kvp.Value.isRead)
                {
                    var clueData = DataManager.Instance?.GetClueData(kvp.Key);
                    if (clueData != null)
                    {
                        list.Add(clueData);
                    }
                }
            }

            return list;
        }

        public int GetUnreadClueCount()
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return 0;

            int count = 0;
            foreach (var kvp in gameState.clueStates)
            {
                if (kvp.Value.isCollected && !kvp.Value.isRead)
                {
                    count++;
                }
            }
            return count;
        }

        public ClueState GetClueState(string clueId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return null;

            if (gameState.clueStates.TryGetValue(clueId, out var clueState))
            {
                return clueState;
            }
            return null;
        }
    }
}
