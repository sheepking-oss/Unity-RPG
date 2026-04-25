using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Data
{
    [CreateAssetMenu(fileName = "NewItem", menuName = "RPG/Data/Item")]
    public class ItemDataSO : BaseDataSO
    {
        [Header("Item Basic Info")]
        [SerializeField]
        private string itemNameKey;
        public string ItemNameKey => itemNameKey;

        [SerializeField]
        [TextArea]
        private string itemDescriptionKey;
        public string ItemDescriptionKey => itemDescriptionKey;

        [SerializeField]
        private ItemType itemType;
        public ItemType ItemType => itemType;

        [SerializeField]
        private Sprite icon;
        public Sprite Icon => icon;

        [Header("Stack and Flags")]
        [SerializeField]
        private int maxStack = 99;
        public int MaxStack => maxStack;

        [SerializeField]
        private bool isStackable = true;
        public bool IsStackable => isStackable;

        [SerializeField]
        private bool isDroppable = true;
        public bool IsDroppable => isDroppable;

        [SerializeField]
        private bool isTradable = true;
        public bool IsTradable => isTradable;

        [SerializeField]
        private bool isKeyItem;
        public bool IsKeyItem => isKeyItem;

        [Header("Use Conditions and Actions")]
        [SerializeField]
        private ConditionDataSO[] useConditions;
        public ConditionDataSO[] UseConditions => useConditions;

        [SerializeField]
        private ActionDataSO[] useActions;
        public ActionDataSO[] UseActions => useActions;

        [Header("Tags")]
        [SerializeField]
        private string specialTag;
        public string SpecialTag => specialTag;

        public ItemData ToData()
        {
            var itemData = new ItemData
            {
                itemId = id,
                itemNameKey = itemNameKey,
                itemDescriptionKey = itemDescriptionKey,
                itemType = itemType,
                iconId = id,
                maxStack = maxStack,
                isStackable = isStackable,
                isDroppable = isDroppable,
                isTradable = isTradable,
                isKeyItem = isKeyItem,
                specialTag = specialTag,
                useConditions = new List<ConditionData>(),
                useActions = new List<ActionData>()
            };

            foreach (var cond in useConditions)
            {
                if (cond != null)
                    itemData.useConditions.Add(cond.ToData());
            }

            foreach (var action in useActions)
            {
                if (action != null)
                    itemData.useActions.Add(action.ToData());
            }

            return itemData;
        }
    }
}
