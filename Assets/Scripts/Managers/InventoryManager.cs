using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Managers
{
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        public event System.Action<string, int> OnItemAdded;
        public event System.Action<string, int> OnItemRemoved;
        public event System.Action<int> OnGoldChanged;

        private const int MAX_SLOTS = 50;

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

        public bool AddItem(string itemId, int count = 1)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0)
                return false;

            var itemData = DataManager.Instance?.GetItemData(itemId);
            if (itemData == null)
            {
                Debug.LogError($"[InventoryManager] Item not found: {itemId}");
                return false;
            }

            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            var inventory = gameState.inventoryState;
            int remaining = count;

            if (itemData.isStackable)
            {
                foreach (var slot in inventory.slots)
                {
                    if (slot.itemId == itemId)
                    {
                        int canAdd = itemData.maxStack - slot.count;
                        if (canAdd > 0)
                        {
                            int addAmount = Mathf.Min(canAdd, remaining);
                            slot.count += addAmount;
                            remaining -= addAmount;

                            if (remaining <= 0)
                                break;
                        }
                    }
                }
            }

            while (remaining > 0 && inventory.slots.Count < MAX_SLOTS)
            {
                int addAmount = itemData.isStackable ? Mathf.Min(remaining, itemData.maxStack) : 1;
                inventory.slots.Add(new InventorySlot
                {
                    itemId = itemId,
                    count = addAmount,
                    isEquipped = false
                });
                remaining -= addAmount;
            }

            int addedCount = count - remaining;
            if (addedCount > 0)
            {
                OnItemAdded?.Invoke(itemId, addedCount);
                Debug.Log($"[InventoryManager] Added {addedCount}x {itemId}");
            }

            return remaining <= 0;
        }

        public bool RemoveItem(string itemId, int count = 1)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0)
                return false;

            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            int currentCount = GetItemCount(itemId);
            if (currentCount < count)
            {
                Debug.LogWarning($"[InventoryManager] Not enough items: {itemId} (have {currentCount}, need {count})");
                return false;
            }

            var inventory = gameState.inventoryState;
            int remaining = count;

            for (int i = inventory.slots.Count - 1; i >= 0; i--)
            {
                var slot = inventory.slots[i];
                if (slot.itemId == itemId)
                {
                    int removeAmount = Mathf.Min(slot.count, remaining);
                    slot.count -= removeAmount;
                    remaining -= removeAmount;

                    if (slot.count <= 0)
                    {
                        inventory.slots.RemoveAt(i);
                    }

                    if (remaining <= 0)
                        break;
                }
            }

            int removedCount = count - remaining;
            if (removedCount > 0)
            {
                OnItemRemoved?.Invoke(itemId, removedCount);
                Debug.Log($"[InventoryManager] Removed {removedCount}x {itemId}");
            }

            return true;
        }

        public bool HasItem(string itemId, int count = 1)
        {
            return GetItemCount(itemId) >= count;
        }

        public int GetItemCount(string itemId)
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return 0;

            var inventory = gameState.inventoryState;
            int count = 0;

            foreach (var slot in inventory.slots)
            {
                if (slot.itemId == itemId)
                {
                    count += slot.count;
                }
            }

            return count;
        }

        public List<ItemData> GetAllItems()
        {
            var list = new List<ItemData>();
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return list;

            var uniqueItems = new HashSet<string>();
            foreach (var slot in gameState.inventoryState.slots)
            {
                if (!uniqueItems.Contains(slot.itemId))
                {
                    var itemData = DataManager.Instance?.GetItemData(slot.itemId);
                    if (itemData != null)
                    {
                        list.Add(itemData);
                        uniqueItems.Add(slot.itemId);
                    }
                }
            }

            return list;
        }

        public List<InventorySlot> GetAllSlots()
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return new List<InventorySlot>();

            return new List<InventorySlot>(gameState.inventoryState.slots);
        }

        public bool UseItem(string itemId)
        {
            var itemData = DataManager.Instance?.GetItemData(itemId);
            if (itemData == null)
                return false;

            if (!HasItem(itemId, 1))
                return false;

            if (!StateManager.Instance.EvaluateAllConditions(itemData.useConditions))
            {
                Debug.LogWarning($"[InventoryManager] Cannot use item: conditions not met - {itemId}");
                return false;
            }

            if (itemData.useActions != null && itemData.useActions.Count > 0)
            {
                ActionExecutor.Instance?.ExecuteActions(itemData.useActions);
            }

            if (itemData.itemType == ItemType.Consumable)
            {
                RemoveItem(itemId, 1);
            }

            return true;
        }

        public int Gold
        {
            get
            {
                var gameState = SaveManager.Instance?.CurrentGameState;
                if (gameState == null)
                    return 0;
                return gameState.inventoryState.gold;
            }
        }

        public bool AddGold(int amount)
        {
            if (amount < 0)
                return false;

            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            gameState.inventoryState.gold += amount;
            OnGoldChanged?.Invoke(gameState.inventoryState.gold);
            Debug.Log($"[InventoryManager] Added {amount} gold. Total: {gameState.inventoryState.gold}");
            return true;
        }

        public bool RemoveGold(int amount)
        {
            if (amount < 0)
                return false;

            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return false;

            if (gameState.inventoryState.gold < amount)
            {
                Debug.LogWarning($"[InventoryManager] Not enough gold: have {gameState.inventoryState.gold}, need {amount}");
                return false;
            }

            gameState.inventoryState.gold -= amount;
            OnGoldChanged?.Invoke(gameState.inventoryState.gold);
            Debug.Log($"[InventoryManager] Removed {amount} gold. Total: {gameState.inventoryState.gold}");
            return true;
        }

        public bool HasGold(int amount)
        {
            return Gold >= amount;
        }

        public int GetUsedSlots()
        {
            var gameState = SaveManager.Instance?.CurrentGameState;
            if (gameState == null)
                return 0;
            return gameState.inventoryState.slots.Count;
        }

        public int GetAvailableSlots()
        {
            return MAX_SLOTS - GetUsedSlots();
        }
    }
}
