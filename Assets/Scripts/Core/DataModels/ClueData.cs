using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class ClueData
    {
        public string clueId;
        public string clueNameKey;
        public string clueDescriptionKey;
        public string clueDetailKey;
        public string clueCategory;
        public string relatedNPCId;
        public string relatedTaskId;
        public string relatedLocationId;
        public string iconId;
        public bool isImportant;
        public bool isHidden;
        public List<string> prerequisiteClueIds;
        public List<ConditionData> unlockConditions;
    }

    [Serializable]
    public class ClueCategoryData
    {
        public string categoryId;
        public string categoryNameKey;
        public string categoryIconId;
        public int sortOrder;
    }
}
