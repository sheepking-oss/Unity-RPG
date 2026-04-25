using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class ItemData
    {
        public string itemId;
        public string itemNameKey;
        public string itemDescriptionKey;
        public ItemType itemType;
        public string iconId;
        public int maxStack;
        public bool isStackable;
        public bool isDroppable;
        public bool isTradable;
        public bool isKeyItem;
        public List<ConditionData> useConditions;
        public List<ActionData> useActions;
        public string specialTag;
    }

    public enum ItemType
    {
        Quest,
        Consumable,
        Equipment,
        Material,
        Key,
        Misc
    }
}
