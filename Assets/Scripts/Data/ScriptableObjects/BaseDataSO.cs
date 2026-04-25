using UnityEngine;

namespace RPG.Data
{
    public class BaseDataSO : ScriptableObject
    {
        [SerializeField]
        protected string id;
        public string Id => id;

        [SerializeField]
        protected bool isActive = true;
        public bool IsActive => isActive;

        [SerializeField]
        protected int sortOrder;
        public int SortOrder => sortOrder;

        public virtual void OnValidate()
        {
        }
    }
}
