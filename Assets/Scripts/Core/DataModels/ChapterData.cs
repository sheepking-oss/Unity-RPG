using System;
using System.Collections.Generic;

namespace RPG.Core
{
    [Serializable]
    public class ChapterData
    {
        public string chapterId;
        public string chapterNameKey;
        public string chapterDescriptionKey;
        public int chapterOrder;
        public string sceneName;
        public List<string> availableTaskIds;
        public List<string> availableNPCIds;
        public List<ConditionData> unlockConditions;
        public List<ActionData> onEnterActions;
        public List<ActionData> onCompleteActions;
        public string nextChapterId;
        public bool isPrologue;
        public bool isEpilogue;
    }
}
