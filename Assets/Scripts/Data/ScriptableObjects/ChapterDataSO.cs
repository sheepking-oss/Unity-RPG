using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Data
{
    [CreateAssetMenu(fileName = "NewChapter", menuName = "RPG/Data/Chapter")]
    public class ChapterDataSO : BaseDataSO
    {
        [Header("Chapter Basic Info")]
        [SerializeField]
        private string chapterNameKey;
        public string ChapterNameKey => chapterNameKey;

        [SerializeField]
        [TextArea]
        private string chapterDescriptionKey;
        public string ChapterDescriptionKey => chapterDescriptionKey;

        [SerializeField]
        private int chapterOrder;
        public int ChapterOrder => chapterOrder;

        [SerializeField]
        private string sceneName;
        public string SceneName => sceneName;

        [Header("Content")]
        [SerializeField]
        private string[] availableTaskIds;
        public string[] AvailableTaskIds => availableTaskIds;

        [SerializeField]
        private string[] availableNPCIds;
        public string[] AvailableNPCIds => availableNPCIds;

        [Header("Conditions and Actions")]
        [SerializeField]
        private ConditionDataSO[] unlockConditions;
        public ConditionDataSO[] UnlockConditions => unlockConditions;

        [SerializeField]
        private ActionDataSO[] onEnterActions;
        public ActionDataSO[] OnEnterActions => onEnterActions;

        [SerializeField]
        private ActionDataSO[] onCompleteActions;
        public ActionDataSO[] OnCompleteActions => onCompleteActions;

        [Header("Progression")]
        [SerializeField]
        private string nextChapterId;
        public string NextChapterId => nextChapterId;

        [Header("Flags")]
        [SerializeField]
        private bool isPrologue;
        public bool IsPrologue => isPrologue;

        [SerializeField]
        private bool isEpilogue;
        public bool IsEpilogue => isEpilogue;

        public ChapterData ToData()
        {
            var chapterData = new ChapterData
            {
                chapterId = id,
                chapterNameKey = chapterNameKey,
                chapterDescriptionKey = chapterDescriptionKey,
                chapterOrder = chapterOrder,
                sceneName = sceneName,
                availableTaskIds = new List<string>(availableTaskIds),
                availableNPCIds = new List<string>(availableNPCIds),
                unlockConditions = new List<ConditionData>(),
                onEnterActions = new List<ActionData>(),
                onCompleteActions = new List<ActionData>(),
                nextChapterId = nextChapterId,
                isPrologue = isPrologue,
                isEpilogue = isEpilogue
            };

            foreach (var cond in unlockConditions)
            {
                if (cond != null)
                    chapterData.unlockConditions.Add(cond.ToData());
            }

            foreach (var action in onEnterActions)
            {
                if (action != null)
                    chapterData.onEnterActions.Add(action.ToData());
            }

            foreach (var action in onCompleteActions)
            {
                if (action != null)
                    chapterData.onCompleteActions.Add(action.ToData());
            }

            return chapterData;
        }
    }
}
