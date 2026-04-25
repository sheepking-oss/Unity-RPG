using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class GameState
    {
        public string saveId;
        public string saveName;
        public DateTime saveTime;
        public int playTimeSeconds;

        public string currentChapterId;
        public string currentSceneName;

        public PlayerState playerState;
        public InventoryState inventoryState;

        public Dictionary<string, NPCState> globalNPCStates;
        public Dictionary<string, FactionState> globalFactionStates;

        public List<string> unlockedEndingIds;
        public List<string> completedChapterIds;

        public Dictionary<string, bool> globalChoiceRecords;
        public Dictionary<string, int> globalCustomIntValues;
        public Dictionary<string, string> globalCustomStringValues;
        public Dictionary<string, bool> globalCustomBoolValues;

        public Dictionary<string, ChapterState> chapterStates;

        [NonSerialized]
        private ChapterState _currentChapterState;

        public ChapterState CurrentChapterState
        {
            get
            {
                if (_currentChapterState == null && !string.IsNullOrEmpty(currentChapterId))
                {
                    if (chapterStates.TryGetValue(currentChapterId, out var state))
                    {
                        _currentChapterState = state;
                    }
                }
                return _currentChapterState;
            }
        }

        public GameState()
        {
            saveId = Guid.NewGuid().ToString();
            saveTime = DateTime.Now;
            playerState = new PlayerState();
            inventoryState = new InventoryState();
            globalNPCStates = new Dictionary<string, NPCState>();
            globalFactionStates = new Dictionary<string, FactionState>();
            unlockedEndingIds = new List<string>();
            completedChapterIds = new List<string>();
            globalChoiceRecords = new Dictionary<string, bool>();
            globalCustomIntValues = new Dictionary<string, int>();
            globalCustomStringValues = new Dictionary<string, string>();
            globalCustomBoolValues = new Dictionary<string, bool>();
            chapterStates = new Dictionary<string, ChapterState>();
        }

        public ChapterState GetOrCreateChapterState(string chapterId)
        {
            if (string.IsNullOrEmpty(chapterId))
                return null;

            if (!chapterStates.TryGetValue(chapterId, out var state))
            {
                state = new ChapterState(chapterId);
                chapterStates[chapterId] = state;
            }

            return state;
        }

        public bool TryGetChapterState(string chapterId, out ChapterState state)
        {
            return chapterStates.TryGetValue(chapterId, out state);
        }

        public void SetCurrentChapter(string chapterId)
        {
            currentChapterId = chapterId;
            _currentChapterState = GetOrCreateChapterState(chapterId);
        }

        public void ClearCurrentChapterState()
        {
            _currentChapterState = null;
        }

        public void ClearChapterState(string chapterId)
        {
            if (chapterStates.TryGetValue(chapterId, out var state))
            {
                state.Clear();
            }
        }

        public void RemoveChapterState(string chapterId)
        {
            chapterStates.Remove(chapterId);
            if (currentChapterId == chapterId)
            {
                _currentChapterState = null;
            }
        }
    }

    [Serializable]
    public class PlayerState
    {
        public string playerName;
        public int level;
        public int experience;
        public float positionX;
        public float positionY;
        public float positionZ;
        public string currentLocationId;
    }

    [Serializable]
    public class TaskState
    {
        public string taskId;
        public TaskStatus status;
        public int currentStep;
        public Dictionary<string, TaskObjectiveState> objectiveStates;
        public DateTime startTime;
        public DateTime? completeTime;
        public int completionCount;

        public TaskState()
        {
            objectiveStates = new Dictionary<string, TaskObjectiveState>();
        }
    }

    [Serializable]
    public class TaskObjectiveState
    {
        public string objectiveId;
        public int currentCount;
        public bool isCompleted;
    }

    [Serializable]
    public class NPCState
    {
        public string npcId;
        public int favorability;
        public FavorabilityLevel favorabilityLevel;
        public string currentLocationId;
        public List<string> completedDialogueIds;
        public List<string> availableDialogueIds;
        public bool isUnlocked;
        public bool isDead;

        public NPCState()
        {
            completedDialogueIds = new List<string>();
            availableDialogueIds = new List<string>();
        }
    }

    [Serializable]
    public class FactionState
    {
        public string factionId;
        public int reputation;
        public ReputationLevel reputationLevel;
    }

    [Serializable]
    public class ClueState
    {
        public string clueId;
        public bool isCollected;
        public bool isRead;
        public DateTime? collectTime;
        public int viewCount;
    }

    [Serializable]
    public class InventoryState
    {
        public List<InventorySlot> slots;
        public int gold;

        public InventoryState()
        {
            slots = new List<InventorySlot>();
        }
    }

    [Serializable]
    public class InventorySlot
    {
        public string itemId;
        public int count;
        public bool isEquipped;
    }

    [Serializable]
    public class DialogueHistoryEntry
    {
        public string dialogueId;
        public string npcId;
        public int viewOrder;
        public DateTime firstViewTime;
        public DateTime lastViewTime;
        public int viewCount;
        public List<string> selectedChoiceIds;
        public bool isCompleted;
        public string endingNodeId;
    }
}
