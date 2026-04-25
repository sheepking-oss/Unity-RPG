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
        public Dictionary<string, TaskState> taskStates;
        public Dictionary<string, NPCState> npcStates;
        public Dictionary<string, FactionState> factionStates;
        public Dictionary<string, ClueState> clueStates;
        public InventoryState inventoryState;
        public Dictionary<string, bool> choiceRecords;
        public Dictionary<string, int> customIntValues;
        public Dictionary<string, string> customStringValues;
        public Dictionary<string, bool> customBoolValues;
        public List<string> unlockedEndingIds;
        public List<string> completedChapterIds;

        public List<TaskHistoryEntry> taskHistory;
        public int globalTaskCompletionCounter;

        public Dictionary<string, DialogueHistoryEntry> dialogueHistory;
        public int globalDialogueViewCounter;

        public GameState()
        {
            saveId = Guid.NewGuid().ToString();
            saveTime = DateTime.Now;
            playerState = new PlayerState();
            taskStates = new Dictionary<string, TaskState>();
            npcStates = new Dictionary<string, NPCState>();
            factionStates = new Dictionary<string, FactionState>();
            clueStates = new Dictionary<string, ClueState>();
            inventoryState = new InventoryState();
            choiceRecords = new Dictionary<string, bool>();
            customIntValues = new Dictionary<string, int>();
            customStringValues = new Dictionary<string, string>();
            customBoolValues = new Dictionary<string, bool>();
            unlockedEndingIds = new List<string>();
            completedChapterIds = new List<string>();
            taskHistory = new List<TaskHistoryEntry>();
            globalTaskCompletionCounter = 0;
            dialogueHistory = new Dictionary<string, DialogueHistoryEntry>();
            globalDialogueViewCounter = 0;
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
