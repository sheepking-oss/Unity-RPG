using UnityEngine;
using RPG.Core;
using System.Collections.Generic;

namespace RPG.Data
{
    [CreateAssetMenu(fileName = "NewEnding", menuName = "RPG/Data/Ending")]
    public class EndingDataSO : BaseDataSO
    {
        [Header("Ending Basic Info")]
        [SerializeField]
        private string endingNameKey;
        public string EndingNameKey => endingNameKey;

        [SerializeField]
        [TextArea]
        private string endingDescriptionKey;
        public string EndingDescriptionKey => endingDescriptionKey;

        [SerializeField]
        private EndingType endingType;
        public EndingType EndingType => endingType;

        [Header("Conditions")]
        [SerializeField]
        private ConditionDataSO[] unlockConditions;
        public ConditionDataSO[] UnlockConditions => unlockConditions;

        [Header("Actions")]
        [SerializeField]
        private ActionDataSO[] onTriggerActions;
        public ActionDataSO[] OnTriggerActions => onTriggerActions;

        [Header("Scene and Cutscene")]
        [SerializeField]
        private string cutsceneId;
        public string CutsceneId => cutsceneId;

        [SerializeField]
        private string sceneName;
        public string SceneName => sceneName;

        [Header("Priority and Flags")]
        [SerializeField]
        private int priority = 0;
        public int Priority => priority;

        [SerializeField]
        private bool isSecret;
        public bool IsSecret => isSecret;

        [SerializeField]
        private bool isTrueEnding;
        public bool IsTrueEnding => isTrueEnding;

        public EndingData ToData()
        {
            var endingData = new EndingData
            {
                endingId = id,
                endingNameKey = endingNameKey,
                endingDescriptionKey = endingDescriptionKey,
                endingType = endingType,
                unlockConditions = new List<ConditionData>(),
                onTriggerActions = new List<ActionData>(),
                cutsceneId = cutsceneId,
                sceneName = sceneName,
                priority = priority,
                isSecret = isSecret,
                isTrueEnding = isTrueEnding
            };

            foreach (var cond in unlockConditions)
            {
                if (cond != null)
                    endingData.unlockConditions.Add(cond.ToData());
            }

            foreach (var action in onTriggerActions)
            {
                if (action != null)
                    endingData.onTriggerActions.Add(action.ToData());
            }

            return endingData;
        }
    }
}
