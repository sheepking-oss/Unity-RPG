using UnityEngine;
using RPG.Core;
using RPG.Data;
using System.Collections.Generic;
using System.IO;

namespace RPG.Managers
{
    public class DataManager : MonoBehaviour
    {
        public static DataManager Instance { get; private set; }

        [Header("Data Sources")]
        [SerializeField]
        private NPCDataSO[] npcDataSOs;
        [SerializeField]
        private TaskDataSO[] taskDataSOs;
        [SerializeField]
        private DialogueDataSO[] dialogueDataSOs;
        [SerializeField]
        private ItemDataSO[] itemDataSOs;
        [SerializeField]
        private ClueDataSO[] clueDataSOs;
        [SerializeField]
        private ChapterDataSO[] chapterDataSOs;
        [SerializeField]
        private EndingDataSO[] endingDataSOs;

        private Dictionary<string, NPCData> npcDataDict;
        private Dictionary<string, TaskData> taskDataDict;
        private Dictionary<string, DialogueData> dialogueDataDict;
        private Dictionary<string, ItemData> itemDataDict;
        private Dictionary<string, ClueData> clueDataDict;
        private Dictionary<string, ChapterData> chapterDataDict;
        private Dictionary<string, EndingData> endingDataDict;

        public bool IsInitialized { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeData();
        }

        private void InitializeData()
        {
            npcDataDict = new Dictionary<string, NPCData>();
            taskDataDict = new Dictionary<string, TaskData>();
            dialogueDataDict = new Dictionary<string, DialogueData>();
            itemDataDict = new Dictionary<string, ItemData>();
            clueDataDict = new Dictionary<string, ClueData>();
            chapterDataDict = new Dictionary<string, ChapterData>();
            endingDataDict = new Dictionary<string, EndingData>();

            LoadFromScriptableObjects();
            LoadFromJSON();

            IsInitialized = true;
            Debug.Log("[DataManager] Data initialization complete.");
        }

        private void LoadFromScriptableObjects()
        {
            foreach (var so in npcDataSOs)
            {
                if (so != null && so.IsActive)
                {
                    var data = so.ToData();
                    npcDataDict[data.npcId] = data;
                }
            }

            foreach (var so in taskDataSOs)
            {
                if (so != null && so.IsActive)
                {
                    var data = so.ToData();
                    taskDataDict[data.taskId] = data;
                }
            }

            foreach (var so in dialogueDataSOs)
            {
                if (so != null && so.IsActive)
                {
                    var data = so.ToData();
                    dialogueDataDict[data.dialogueId] = data;
                }
            }

            foreach (var so in itemDataSOs)
            {
                if (so != null && so.IsActive)
                {
                    var data = so.ToData();
                    itemDataDict[data.itemId] = data;
                }
            }

            foreach (var so in clueDataSOs)
            {
                if (so != null && so.IsActive)
                {
                    var data = so.ToData();
                    clueDataDict[data.clueId] = data;
                }
            }

            foreach (var so in chapterDataSOs)
            {
                if (so != null && so.IsActive)
                {
                    var data = so.ToData();
                    chapterDataDict[data.chapterId] = data;
                }
            }

            foreach (var so in endingDataSOs)
            {
                if (so != null && so.IsActive)
                {
                    var data = so.ToData();
                    endingDataDict[data.endingId] = data;
                }
            }
        }

        private void LoadFromJSON()
        {
            string jsonPath = Path.Combine(Application.streamingAssetsPath, "GameData");
            if (!Directory.Exists(jsonPath))
            {
                Debug.Log("[DataManager] JSON data directory not found: " + jsonPath);
                return;
            }

            LoadNPCFromJSON(jsonPath);
            LoadTasksFromJSON(jsonPath);
            LoadDialoguesFromJSON(jsonPath);
            LoadItemsFromJSON(jsonPath);
            LoadCluesFromJSON(jsonPath);
            LoadChaptersFromJSON(jsonPath);
            LoadEndingsFromJSON(jsonPath);
        }

        private void LoadNPCFromJSON(string basePath)
        {
            string npcPath = Path.Combine(basePath, "NPCs");
            if (!Directory.Exists(npcPath)) return;

            foreach (string file in Directory.GetFiles(npcPath, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var data = JsonUtility.FromJson<NPCData>(json);
                    npcDataDict[data.npcId] = data;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[DataManager] Failed to load NPC JSON: {file}\n{e.Message}");
                }
            }
        }

        private void LoadTasksFromJSON(string basePath)
        {
            string path = Path.Combine(basePath, "Tasks");
            if (!Directory.Exists(path)) return;

            foreach (string file in Directory.GetFiles(path, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var data = JsonUtility.FromJson<TaskData>(json);
                    taskDataDict[data.taskId] = data;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[DataManager] Failed to load Task JSON: {file}\n{e.Message}");
                }
            }
        }

        private void LoadDialoguesFromJSON(string basePath)
        {
            string path = Path.Combine(basePath, "Dialogues");
            if (!Directory.Exists(path)) return;

            foreach (string file in Directory.GetFiles(path, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var data = JsonUtility.FromJson<DialogueData>(json);
                    dialogueDataDict[data.dialogueId] = data;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[DataManager] Failed to load Dialogue JSON: {file}\n{e.Message}");
                }
            }
        }

        private void LoadItemsFromJSON(string basePath)
        {
            string path = Path.Combine(basePath, "Items");
            if (!Directory.Exists(path)) return;

            foreach (string file in Directory.GetFiles(path, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var data = JsonUtility.FromJson<ItemData>(json);
                    itemDataDict[data.itemId] = data;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[DataManager] Failed to load Item JSON: {file}\n{e.Message}");
                }
            }
        }

        private void LoadCluesFromJSON(string basePath)
        {
            string path = Path.Combine(basePath, "Clues");
            if (!Directory.Exists(path)) return;

            foreach (string file in Directory.GetFiles(path, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var data = JsonUtility.FromJson<ClueData>(json);
                    clueDataDict[data.clueId] = data;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[DataManager] Failed to load Clue JSON: {file}\n{e.Message}");
                }
            }
        }

        private void LoadChaptersFromJSON(string basePath)
        {
            string path = Path.Combine(basePath, "Chapters");
            if (!Directory.Exists(path)) return;

            foreach (string file in Directory.GetFiles(path, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var data = JsonUtility.FromJson<ChapterData>(json);
                    chapterDataDict[data.chapterId] = data;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[DataManager] Failed to load Chapter JSON: {file}\n{e.Message}");
                }
            }
        }

        private void LoadEndingsFromJSON(string basePath)
        {
            string path = Path.Combine(basePath, "Endings");
            if (!Directory.Exists(path)) return;

            foreach (string file in Directory.GetFiles(path, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var data = JsonUtility.FromJson<EndingData>(json);
                    endingDataDict[data.endingId] = data;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[DataManager] Failed to load Ending JSON: {file}\n{e.Message}");
                }
            }
        }

        public NPCData GetNPCData(string npcId)
        {
            npcDataDict.TryGetValue(npcId, out var data);
            return data;
        }

        public TaskData GetTaskData(string taskId)
        {
            taskDataDict.TryGetValue(taskId, out var data);
            return data;
        }

        public DialogueData GetDialogueData(string dialogueId)
        {
            dialogueDataDict.TryGetValue(dialogueId, out var data);
            return data;
        }

        public ItemData GetItemData(string itemId)
        {
            itemDataDict.TryGetValue(itemId, out var data);
            return data;
        }

        public ClueData GetClueData(string clueId)
        {
            clueDataDict.TryGetValue(clueId, out var data);
            return data;
        }

        public ChapterData GetChapterData(string chapterId)
        {
            chapterDataDict.TryGetValue(chapterId, out var data);
            return data;
        }

        public EndingData GetEndingData(string endingId)
        {
            endingDataDict.TryGetValue(endingId, out var data);
            return data;
        }

        public List<NPCData> GetAllNPCs()
        {
            return new List<NPCData>(npcDataDict.Values);
        }

        public List<TaskData> GetAllTasks()
        {
            return new List<TaskData>(taskDataDict.Values);
        }

        public List<DialogueData> GetAllDialogues()
        {
            return new List<DialogueData>(dialogueDataDict.Values);
        }

        public List<ItemData> GetAllItems()
        {
            return new List<ItemData>(itemDataDict.Values);
        }

        public List<ClueData> GetAllClues()
        {
            return new List<ClueData>(clueDataDict.Values);
        }

        public List<ChapterData> GetAllChapters()
        {
            return new List<ChapterData>(chapterDataDict.Values);
        }

        public List<EndingData> GetAllEndings()
        {
            return new List<EndingData>(endingDataDict.Values);
        }

        public List<TaskData> GetTasksByType(TaskType type)
        {
            var list = new List<TaskData>();
            foreach (var task in taskDataDict.Values)
            {
                if (task.taskType == type)
                    list.Add(task);
            }
            return list;
        }

        public List<DialogueData> GetDialoguesByNPC(string npcId)
        {
            var list = new List<DialogueData>();
            foreach (var dialogue in dialogueDataDict.Values)
            {
                if (dialogue.npcId == npcId)
                    list.Add(dialogue);
            }
            return list;
        }
    }
}
