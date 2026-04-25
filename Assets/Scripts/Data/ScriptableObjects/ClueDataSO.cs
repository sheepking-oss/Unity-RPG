using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Data
{
    [CreateAssetMenu(fileName = "NewClue", menuName = "RPG/Data/Clue")]
    public class ClueDataSO : BaseDataSO
    {
        [Header("Clue Basic Info")]
        [SerializeField]
        private string clueNameKey;
        public string ClueNameKey => clueNameKey;

        [SerializeField]
        [TextArea]
        private string clueDescriptionKey;
        public string ClueDescriptionKey => clueDescriptionKey;

        [SerializeField]
        [TextArea]
        private string clueDetailKey;
        public string ClueDetailKey => clueDetailKey;

        [Header("Category and Relations")]
        [SerializeField]
        private string clueCategory;
        public string ClueCategory => clueCategory;

        [SerializeField]
        private string relatedNPCId;
        public string RelatedNPCId => relatedNPCId;

        [SerializeField]
        private string relatedTaskId;
        public string RelatedTaskId => relatedTaskId;

        [SerializeField]
        private string relatedLocationId;
        public string RelatedLocationId => relatedLocationId;

        [Header("Visual")]
        [SerializeField]
        private Sprite icon;
        public Sprite Icon => icon;

        [Header("Prerequisites and Conditions")]
        [SerializeField]
        private string[] prerequisiteClueIds;
        public string[] PrerequisiteClueIds => prerequisiteClueIds;

        [SerializeField]
        private ConditionDataSO[] unlockConditions;
        public ConditionDataSO[] UnlockConditions => unlockConditions;

        [Header("Flags")]
        [SerializeField]
        private bool isImportant;
        public bool IsImportant => isImportant;

        [SerializeField]
        private bool isHidden;
        public bool IsHidden => isHidden;

        public ClueData ToData()
        {
            var clueData = new ClueData
            {
                clueId = id,
                clueNameKey = clueNameKey,
                clueDescriptionKey = clueDescriptionKey,
                clueDetailKey = clueDetailKey,
                clueCategory = clueCategory,
                relatedNPCId = relatedNPCId,
                relatedTaskId = relatedTaskId,
                relatedLocationId = relatedLocationId,
                iconId = id,
                isImportant = isImportant,
                isHidden = isHidden,
                prerequisiteClueIds = new List<string>(prerequisiteClueIds),
                unlockConditions = new List<ConditionData>()
            };

            foreach (var cond in unlockConditions)
            {
                if (cond != null)
                    clueData.unlockConditions.Add(cond.ToData());
            }

            return clueData;
        }
    }

    [CreateAssetMenu(fileName = "NewClueCategory", menuName = "RPG/Data/Clue Category")]
    public class ClueCategoryDataSO : BaseDataSO
    {
        [Header("Category Info")]
        [SerializeField]
        private string categoryNameKey;
        public string CategoryNameKey => categoryNameKey;

        [SerializeField]
        private Sprite icon;
        public Sprite Icon => icon;

        [SerializeField]
        private int sortOrder;
        public int SortOrder => sortOrder;

        public ClueCategoryData ToData()
        {
            return new ClueCategoryData
            {
                categoryId = id,
                categoryNameKey = categoryNameKey,
                categoryIconId = id,
                sortOrder = sortOrder
            };
        }
    }
}
