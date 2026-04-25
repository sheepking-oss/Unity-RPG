using UnityEngine;
using RPG.Managers;

namespace RPG.Core
{
    public class GameBootstrapper : MonoBehaviour
    {
        [Header("Managers")]
        [SerializeField]
        private DataManager dataManager;
        [SerializeField]
        private SaveManager saveManager;
        [SerializeField]
        private StateManager stateManager;
        [SerializeField]
        private DialogueManager dialogueManager;
        [SerializeField]
        private TaskManager taskManager;
        [SerializeField]
        private ClueManager clueManager;
        [SerializeField]
        private InventoryManager inventoryManager;
        [SerializeField]
        private ChapterManager chapterManager;
        [SerializeField]
        private EndingManager endingManager;
        [SerializeField]
        private ActionExecutor actionExecutor;

        public static GameBootstrapper Instance { get; private set; }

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

            InitializeManagers();
        }

        private void InitializeManagers()
        {
            if (dataManager == null)
            {
                var dm = FindObjectOfType<DataManager>();
                if (dm == null)
                {
                    var go = new GameObject("DataManager");
                    dataManager = go.AddComponent<DataManager>();
                }
                else
                {
                    dataManager = dm;
                }
            }

            if (saveManager == null)
            {
                var sm = FindObjectOfType<SaveManager>();
                if (sm == null)
                {
                    var go = new GameObject("SaveManager");
                    saveManager = go.AddComponent<SaveManager>();
                }
                else
                {
                    saveManager = sm;
                }
            }

            if (stateManager == null)
            {
                var sm = FindObjectOfType<StateManager>();
                if (sm == null)
                {
                    var go = new GameObject("StateManager");
                    stateManager = go.AddComponent<StateManager>();
                }
                else
                {
                    stateManager = sm;
                }
            }

            if (dialogueManager == null)
            {
                var dm = FindObjectOfType<DialogueManager>();
                if (dm == null)
                {
                    var go = new GameObject("DialogueManager");
                    dialogueManager = go.AddComponent<DialogueManager>();
                }
                else
                {
                    dialogueManager = dm;
                }
            }

            if (taskManager == null)
            {
                var tm = FindObjectOfType<TaskManager>();
                if (tm == null)
                {
                    var go = new GameObject("TaskManager");
                    taskManager = go.AddComponent<TaskManager>();
                }
                else
                {
                    taskManager = tm;
                }
            }

            if (clueManager == null)
            {
                var cm = FindObjectOfType<ClueManager>();
                if (cm == null)
                {
                    var go = new GameObject("ClueManager");
                    clueManager = go.AddComponent<ClueManager>();
                }
                else
                {
                    clueManager = cm;
                }
            }

            if (inventoryManager == null)
            {
                var im = FindObjectOfType<InventoryManager>();
                if (im == null)
                {
                    var go = new GameObject("InventoryManager");
                    inventoryManager = go.AddComponent<InventoryManager>();
                }
                else
                {
                    inventoryManager = im;
                }
            }

            if (chapterManager == null)
            {
                var cm = FindObjectOfType<ChapterManager>();
                if (cm == null)
                {
                    var go = new GameObject("ChapterManager");
                    chapterManager = go.AddComponent<ChapterManager>();
                }
                else
                {
                    chapterManager = cm;
                }
            }

            if (endingManager == null)
            {
                var em = FindObjectOfType<EndingManager>();
                if (em == null)
                {
                    var go = new GameObject("EndingManager");
                    endingManager = go.AddComponent<EndingManager>();
                }
                else
                {
                    endingManager = em;
                }
            }

            if (actionExecutor == null)
            {
                var ae = FindObjectOfType<ActionExecutor>();
                if (ae == null)
                {
                    var go = new GameObject("ActionExecutor");
                    actionExecutor = go.AddComponent<ActionExecutor>();
                }
                else
                {
                    actionExecutor = ae;
                }
            }

            IsInitialized = true;
            Debug.Log("[GameBootstrapper] All managers initialized.");
        }

        public void StartNewGame()
        {
            if (saveManager == null)
            {
                Debug.LogError("[GameBootstrapper] SaveManager not initialized.");
                return;
            }

            saveManager.StartNewGame();
            Debug.Log("[GameBootstrapper] New game started.");
        }

        public bool LoadGame(string saveName)
        {
            if (saveManager == null)
            {
                Debug.LogError("[GameBootstrapper] SaveManager not initialized.");
                return false;
            }

            return saveManager.LoadGame(saveName);
        }

        public void QuickSave()
        {
            saveManager?.QuickSave();
        }

        public bool QuickLoad()
        {
            if (saveManager != null)
                return saveManager.QuickLoad();
            return false;
        }
    }
}
