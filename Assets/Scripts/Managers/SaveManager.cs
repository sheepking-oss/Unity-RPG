using UnityEngine;
using RPG.Core;
using System.IO;
using System.Collections.Generic;
using System.Text;

namespace RPG.Managers
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        public event System.Action<GameState> OnGameSaved;
        public event System.Action<GameState> OnGameLoaded;
        public event System.Action OnNewGameStarted;
        public event System.Action<string> OnChapterSaved;
        public event System.Action<string> OnChapterLoaded;

        private const string SAVE_FILE_EXTENSION = ".rpg";
        private const string SAVE_FOLDER_NAME = "Saves";
        private const string CHAPTER_STATE_SUBFOLDER = "ChapterStates";
        private const string QUICK_SAVE_NAME = "QuickSave";
        private const int CURRENT_SAVE_VERSION = 2;

        private string saveDirectory;
        private string chapterStateDirectory;

        [Header("Settings")]
        [SerializeField]
        private bool useSeparateChapterFiles = true;
        [SerializeField]
        private bool enableAutoSave = true;
        [SerializeField]
        private int autoSaveIntervalMinutes = 5;

        [Header("Debug")]
        [SerializeField]
        private bool enableLogging = true;
        [SerializeField]
        private bool enableDetailedLogging = false;

        public GameState CurrentGameState { get; private set; }
        public bool HasActiveSave => CurrentGameState != null;
        public int SaveVersion => CURRENT_SAVE_VERSION;

        private float _autoSaveTimer;
        private StringBuilder _logBuilder = new StringBuilder();
        private const string LOG_PREFIX = "[SaveManager]";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeSaveDirectory();
        }

        private void Update()
        {
            if (enableAutoSave && HasActiveSave)
            {
                _autoSaveTimer += Time.deltaTime;
                if (_autoSaveTimer >= autoSaveIntervalMinutes * 60f)
                {
                    _autoSaveTimer = 0f;
                    QuickSave();
                }
            }
        }

        private void InitializeSaveDirectory()
        {
            saveDirectory = Path.Combine(Application.persistentDataPath, SAVE_FOLDER_NAME);
            chapterStateDirectory = Path.Combine(saveDirectory, CHAPTER_STATE_SUBFOLDER);

            if (!Directory.Exists(saveDirectory))
            {
                Directory.CreateDirectory(saveDirectory);
            }

            if (!Directory.Exists(chapterStateDirectory))
            {
                Directory.CreateDirectory(chapterStateDirectory);
            }

            if (enableLogging)
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine($"{LOG_PREFIX} Directories initialized:");
                _logBuilder.AppendLine($"  Save Directory: {saveDirectory}");
                _logBuilder.AppendLine($"  Chapter State Directory: {chapterStateDirectory}");
                Debug.Log(_logBuilder.ToString());
            }
        }

        public void StartNewGame()
        {
            CurrentGameState = CreateNewGameState();
            _autoSaveTimer = 0f;

            if (enableLogging)
            {
                Debug.Log($"{LOG_PREFIX} New game started. Save version: {CURRENT_SAVE_VERSION}");
            }

            OnNewGameStarted?.Invoke();
        }

        private GameState CreateNewGameState()
        {
            var state = new GameState
            {
                saveName = "New Game",
                currentChapterId = "chapter_00",
                currentSceneName = "Scene_Prologue",
                playerState = new PlayerState
                {
                    playerName = "Player",
                    level = 1,
                    experience = 0
                }
            };

            InitializeDefaultNPCStates(state);
            InitializeDefaultFactionStates(state);

            var chapterState = state.GetOrCreateChapterState("chapter_00");
            chapterState.isInitialized = true;
            chapterState.enterTime = System.DateTime.Now;

            return state;
        }

        private void InitializeDefaultNPCStates(GameState state)
        {
            if (DataManager.Instance == null) return;

            var allNPCs = DataManager.Instance.GetAllNPCs();
            foreach (var npc in allNPCs)
            {
                var npcState = new NPCState
                {
                    npcId = npc.npcId,
                    favorability = npc.baseFavorability,
                    favorabilityLevel = CalculateFavorabilityLevel(npc.baseFavorability),
                    currentLocationId = npc.locationId,
                    isUnlocked = true,
                    isDead = false
                };

                npcState.availableDialogueIds = new List<string>(npc.dialogueIds);

                state.globalNPCStates[npc.npcId] = npcState;
            }

            if (enableDetailedLogging)
            {
                Debug.Log($"{LOG_PREFIX} Initialized {allNPCs.Count} NPC states");
            }
        }

        private void InitializeDefaultFactionStates(GameState state)
        {
            state.globalFactionStates = new Dictionary<string, FactionState>();
        }

        public void SaveGame(string saveName)
        {
            if (CurrentGameState == null)
            {
                Debug.LogError($"{LOG_PREFIX} Cannot save: No active game state.");
                return;
            }

            CurrentGameState.saveName = saveName;
            CurrentGameState.saveTime = System.DateTime.Now;

            if (!string.IsNullOrEmpty(CurrentGameState.currentChapterId))
            {
                SaveCurrentChapterToGameState();
            }

            string saveJson = SerializeGameState(CurrentGameState);
            string filePath = GetSaveFilePath(saveName);

            try
            {
                File.WriteAllText(filePath, saveJson);

                if (useSeparateChapterFiles)
                {
                    SaveAllChapterStatesSeparately(CurrentGameState, saveName);
                }

                OnGameSaved?.Invoke(CurrentGameState);

                if (enableLogging)
                {
                    _logBuilder.Clear();
                    _logBuilder.AppendLine($"{LOG_PREFIX} Game saved: {saveName}");
                    _logBuilder.AppendLine($"  Path: {filePath}");
                    _logBuilder.AppendLine($"  Chapters: {CurrentGameState.chapterStates?.Count ?? 0}");
                    Debug.Log(_logBuilder.ToString());
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"{LOG_PREFIX} Failed to save game: {e.Message}");
            }
        }

        private void SaveCurrentChapterToGameState()
        {
            var chapterStateManager = ChapterStateManager.Instance;
            if (chapterStateManager == null)
                return;

            var currentChapterId = chapterStateManager.CurrentChapterId;
            var currentChapterState = chapterStateManager.CurrentChapterState;

            if (string.IsNullOrEmpty(currentChapterId) || currentChapterState == null)
                return;

            var gameChapterState = CurrentGameState.GetOrCreateChapterState(currentChapterId);
            gameChapterState.MergeFrom(currentChapterState);
            gameChapterState.leaveTime = System.DateTime.Now;

            if (enableDetailedLogging)
            {
                Debug.Log($"{LOG_PREFIX} Saved current chapter state: {currentChapterId}");
            }
        }

        private void SaveAllChapterStatesSeparately(GameState state, string saveName)
        {
            if (state.chapterStates == null)
                return;

            foreach (var kvp in state.chapterStates)
            {
                string chapterId = kvp.Key;
                var chapterState = kvp.Value;

                string chapterFileName = $"{saveName}_{chapterId}{SAVE_FILE_EXTENSION}";
                string chapterPath = Path.Combine(chapterStateDirectory, chapterFileName);

                try
                {
                    string chapterJson = JsonUtility.ToJson(chapterState, prettyPrint: true);
                    File.WriteAllText(chapterPath, chapterJson);
                    OnChapterSaved?.Invoke(chapterId);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"{LOG_PREFIX} Failed to save chapter {chapterId}: {e.Message}");
                }
            }

            if (enableDetailedLogging)
            {
                Debug.Log($"{LOG_PREFIX} Saved {state.chapterStates.Count} chapter states separately");
            }
        }

        public void QuickSave()
        {
            SaveGame(QUICK_SAVE_NAME);
        }

        public bool LoadGame(string saveName)
        {
            string filePath = GetSaveFilePath(saveName);
            if (!File.Exists(filePath))
            {
                Debug.LogError($"{LOG_PREFIX} Save file not found: {saveName}");
                return false;
            }

            try
            {
                string saveJson = File.ReadAllText(filePath);
                CurrentGameState = DeserializeGameState(saveJson);

                if (CurrentGameState != null)
                {
                    MigrateGameState(CurrentGameState);

                    if (useSeparateChapterFiles)
                    {
                        LoadChapterStatesSeparately(CurrentGameState, saveName);
                    }

                    if (!string.IsNullOrEmpty(CurrentGameState.currentChapterId))
                    {
                        CurrentGameState.SetCurrentChapter(CurrentGameState.currentChapterId);
                    }

                    _autoSaveTimer = 0f;
                    OnGameLoaded?.Invoke(CurrentGameState);

                    if (enableLogging)
                    {
                        _logBuilder.Clear();
                        _logBuilder.AppendLine($"{LOG_PREFIX} Game loaded: {saveName}");
                        _logBuilder.AppendLine($"  Current Chapter: {CurrentGameState.currentChapterId}");
                        _logBuilder.AppendLine($"  Chapters: {CurrentGameState.chapterStates?.Count ?? 0}");
                        Debug.Log(_logBuilder.ToString());
                    }

                    return true;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"{LOG_PREFIX} Failed to load game: {e.Message}");
            }

            return false;
        }

        private void MigrateGameState(GameState state)
        {
            // 向后兼容处理
            if (state.chapterStates == null)
            {
                state.chapterStates = new Dictionary<string, ChapterState>();
            }

            if (state.globalNPCStates == null)
            {
                state.globalNPCStates = new Dictionary<string, NPCState>();
            }

            if (state.globalFactionStates == null)
            {
                state.globalFactionStates = new Dictionary<string, FactionState>();
            }

            if (state.globalChoiceRecords == null)
            {
                state.globalChoiceRecords = new Dictionary<string, bool>();
            }

            if (state.globalCustomIntValues == null)
            {
                state.globalCustomIntValues = new Dictionary<string, int>();
            }

            if (state.globalCustomStringValues == null)
            {
                state.globalCustomStringValues = new Dictionary<string, string>();
            }

            if (state.globalCustomBoolValues == null)
            {
                state.globalCustomBoolValues = new Dictionary<string, bool>();
            }

            if (enableDetailedLogging)
            {
                Debug.Log($"{LOG_PREFIX} Game state migrated to version {CURRENT_SAVE_VERSION}");
            }
        }

        private void LoadChapterStatesSeparately(GameState state, string saveName)
        {
            if (!Directory.Exists(chapterStateDirectory))
                return;

            string searchPattern = $"{saveName}_*{SAVE_FILE_EXTENSION}";
            string[] chapterFiles = Directory.GetFiles(chapterStateDirectory, searchPattern);

            foreach (string file in chapterFiles)
            {
                try
                {
                    string chapterJson = File.ReadAllText(file);
                    var chapterState = JsonUtility.FromJson<ChapterState>(chapterJson);

                    if (chapterState != null && !string.IsNullOrEmpty(chapterState.chapterId))
                    {
                        state.chapterStates[chapterState.chapterId] = chapterState;
                        OnChapterLoaded?.Invoke(chapterState.chapterId);
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"{LOG_PREFIX} Failed to load chapter state from {file}: {e.Message}");
                }
            }

            if (enableDetailedLogging)
            {
                Debug.Log($"{LOG_PREFIX} Loaded {chapterFiles.Length} chapter states separately");
            }
        }

        public bool QuickLoad()
        {
            return LoadGame(QUICK_SAVE_NAME);
        }

        public List<SaveFileInfo> GetAllSaveFiles()
        {
            var saveFiles = new List<SaveFileInfo>();

            if (!Directory.Exists(saveDirectory))
                return saveFiles;

            string[] files = Directory.GetFiles(saveDirectory, $"*{SAVE_FILE_EXTENSION}");
            foreach (string file in files)
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var state = DeserializeGameState(json);
                    if (state != null)
                    {
                        saveFiles.Add(new SaveFileInfo
                        {
                            SaveName = state.saveName,
                            SaveTime = state.saveTime,
                            PlayTimeSeconds = state.playTimeSeconds,
                            CurrentChapterId = state.currentChapterId,
                            ChapterCount = state.chapterStates?.Count ?? 0,
                            FilePath = file
                        });
                    }
                }
                catch
                {
                    continue;
                }
            }

            saveFiles.Sort((a, b) => b.SaveTime.CompareTo(a.SaveTime));
            return saveFiles;
        }

        public void DeleteSave(string saveName)
        {
            string filePath = GetSaveFilePath(saveName);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);

                if (useSeparateChapterFiles)
                {
                    DeleteChapterStatesForSave(saveName);
                }

                if (enableLogging)
                {
                    Debug.Log($"{LOG_PREFIX} Save deleted: {saveName}");
                }
            }
        }

        private void DeleteChapterStatesForSave(string saveName)
        {
            if (!Directory.Exists(chapterStateDirectory))
                return;

            string searchPattern = $"{saveName}_*{SAVE_FILE_EXTENSION}";
            string[] chapterFiles = Directory.GetFiles(chapterStateDirectory, searchPattern);

            foreach (string file in chapterFiles)
            {
                try
                {
                    File.Delete(file);
                }
                catch { }
            }

            if (enableDetailedLogging)
            {
                Debug.Log($"{LOG_PREFIX} Deleted {chapterFiles.Length} chapter state files for save: {saveName}");
            }
        }

        public bool HasQuickSave()
        {
            return File.Exists(GetSaveFilePath(QUICK_SAVE_NAME));
        }

        public void ResetToNewGame()
        {
            CurrentGameState = null;
            _autoSaveTimer = 0f;
        }

        private string GetSaveFilePath(string saveName)
        {
            string safeName = string.Join("_", saveName.Split(Path.GetInvalidFileNameChars()));
            return Path.Combine(saveDirectory, safeName + SAVE_FILE_EXTENSION);
        }

        private string SerializeGameState(GameState state)
        {
            return JsonUtility.ToJson(state, prettyPrint: true);
        }

        private GameState DeserializeGameState(string json)
        {
            try
            {
                return JsonUtility.FromJson<GameState>(json);
            }
            catch
            {
                return null;
            }
        }

        private FavorabilityLevel CalculateFavorabilityLevel(int favorability)
        {
            if (favorability < -50) return FavorabilityLevel.Enemy;
            if (favorability < -10) return FavorabilityLevel.Dislike;
            if (favorability < 30) return FavorabilityLevel.Neutral;
            if (favorability < 60) return FavorabilityLevel.Friendly;
            if (favorability < 85) return FavorabilityLevel.Trusted;
            return FavorabilityLevel.Loved;
        }
    }

    public class SaveFileInfo
    {
        public string SaveName { get; set; }
        public System.DateTime SaveTime { get; set; }
        public int PlayTimeSeconds { get; set; }
        public string CurrentChapterId { get; set; }
        public int ChapterCount { get; set; }
        public string FilePath { get; set; }
    }
}
