using UnityEngine;
using RPG.Core;
using System.IO;
using System.Collections.Generic;

namespace RPG.Managers
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        public event System.Action<GameState> OnGameSaved;
        public event System.Action<GameState> OnGameLoaded;
        public event System.Action OnNewGameStarted;

        private const string SAVE_FILE_EXTENSION = ".rpg";
        private const string SAVE_FOLDER_NAME = "Saves";
        private const string QUICK_SAVE_NAME = "QuickSave";

        private string saveDirectory;

        public GameState CurrentGameState { get; private set; }
        public bool HasActiveSave => CurrentGameState != null;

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

        private void InitializeSaveDirectory()
        {
            saveDirectory = Path.Combine(Application.persistentDataPath, SAVE_FOLDER_NAME);
            if (!Directory.Exists(saveDirectory))
            {
                Directory.CreateDirectory(saveDirectory);
            }
            Debug.Log($"[SaveManager] Save directory: {saveDirectory}");
        }

        public void StartNewGame()
        {
            CurrentGameState = CreateNewGameState();
            OnNewGameStarted?.Invoke();
            Debug.Log("[SaveManager] New game started.");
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

                state.npcStates[npc.npcId] = npcState;
            }
        }

        private void InitializeDefaultFactionStates(GameState state)
        {
            state.factionStates = new Dictionary<string, FactionState>();
        }

        public void SaveGame(string saveName)
        {
            if (CurrentGameState == null)
            {
                Debug.LogError("[SaveManager] Cannot save: No active game state.");
                return;
            }

            CurrentGameState.saveName = saveName;
            CurrentGameState.saveTime = System.DateTime.Now;

            string saveJson = SerializeGameState(CurrentGameState);
            string filePath = GetSaveFilePath(saveName);

            try
            {
                File.WriteAllText(filePath, saveJson);
                OnGameSaved?.Invoke(CurrentGameState);
                Debug.Log($"[SaveManager] Game saved: {saveName}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to save game: {e.Message}");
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
                Debug.LogError($"[SaveManager] Save file not found: {saveName}");
                return false;
            }

            try
            {
                string saveJson = File.ReadAllText(filePath);
                CurrentGameState = DeserializeGameState(saveJson);

                if (CurrentGameState != null)
                {
                    OnGameLoaded?.Invoke(CurrentGameState);
                    Debug.Log($"[SaveManager] Game loaded: {saveName}");
                    return true;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to load game: {e.Message}");
            }

            return false;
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
                Debug.Log($"[SaveManager] Save deleted: {saveName}");
            }
        }

        public bool HasQuickSave()
        {
            return File.Exists(GetSaveFilePath(QUICK_SAVE_NAME));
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
        public string FilePath { get; set; }
    }
}
