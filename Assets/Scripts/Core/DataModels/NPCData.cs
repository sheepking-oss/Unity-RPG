using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class NPCData
    {
        public string npcId;
        public string npcNameKey;
        public string displayName;
        public string portraitId;
        public string defaultPortraitId;
        public string factionId;
        public int baseFavorability;
        public string locationId;
        public List<string> dialogueIds;
        public List<string> taskIds;
        public bool isImportant;
        public bool isShopkeeper;
        public string specialTag;
    }

    [Serializable]
    public class FactionData
    {
        public string factionId;
        public string factionNameKey;
        public int baseReputation;
        public List<FactionRelationData> factionRelations;
    }

    [Serializable]
    public class FactionRelationData
    {
        public string targetFactionId;
        public FactionRelationType relationType;
    }

    public enum FactionRelationType
    {
        Ally,
        Neutral,
        Enemy
    }
}
