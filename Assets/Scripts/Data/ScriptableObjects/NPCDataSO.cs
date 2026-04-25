using UnityEngine;
using RPG.Core;

namespace RPG.Data
{
    [CreateAssetMenu(fileName = "NewNPC", menuName = "RPG/Data/NPC")]
    public class NPCDataSO : BaseDataSO
    {
        [Header("NPC Basic Info")]
        [SerializeField]
        private string npcNameKey;
        public string NPCNameKey => npcNameKey;

        [SerializeField]
        private string displayName;
        public string DisplayName => displayName;

        [SerializeField]
        private Sprite portrait;
        public Sprite Portrait => portrait;

        [SerializeField]
        private string defaultPortraitId;
        public string DefaultPortraitId => defaultPortraitId;

        [Header("Faction and Relations")]
        [SerializeField]
        private string factionId;
        public string FactionId => factionId;

        [SerializeField]
        private int baseFavorability = 50;
        public int BaseFavorability => baseFavorability;

        [Header("Location")]
        [SerializeField]
        private string locationId;
        public string LocationId => locationId;

        [Header("Dialogue and Tasks")]
        [SerializeField]
        private string[] dialogueIds;
        public string[] DialogueIds => dialogueIds;

        [SerializeField]
        private string[] taskIds;
        public string[] TaskIds => taskIds;

        [Header("Flags")]
        [SerializeField]
        private bool isImportant;
        public bool IsImportant => isImportant;

        [SerializeField]
        private bool isShopkeeper;
        public bool IsShopkeeper => isShopkeeper;

        [SerializeField]
        private string specialTag;
        public string SpecialTag => specialTag;

        public NPCData ToData()
        {
            return new NPCData
            {
                npcId = id,
                npcNameKey = npcNameKey,
                displayName = displayName,
                portraitId = defaultPortraitId,
                defaultPortraitId = defaultPortraitId,
                factionId = factionId,
                baseFavorability = baseFavorability,
                locationId = locationId,
                dialogueIds = new System.Collections.Generic.List<string>(dialogueIds),
                taskIds = new System.Collections.Generic.List<string>(taskIds),
                isImportant = isImportant,
                isShopkeeper = isShopkeeper,
                specialTag = specialTag
            };
        }
    }
}
