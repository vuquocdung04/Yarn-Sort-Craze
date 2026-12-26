using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace YarnSortCraze
{
    [Serializable]
    public class TutorialEntry
    {
        [Min(1)] public int level = 1;
        [Tooltip("Mở bảng giải thích luật gộp trước khi chỉ tay.")]
        public bool showMergeRule;
        [Tooltip("Cột được chỉ tay, đếm từ 0 ở bên trái.")]
        public int[] columns = { 0 };
        [Tooltip("Chỉ cho chạm các cuộn được chỉ tay. Len chưa hút cho tới khi chạm hết và gộp xong.")]
        public bool forceTaps;
        [ValueDropdown("@LocalizationKeys.All")] public string tipKey;
    }

    [CreateAssetMenu(menuName = "Yarn Sort Craze/Tutorial/Tutorial Catalog", fileName = "TutorialCatalogSO")]
    public class TutorialCatalogSO : ScriptableObject
    {
        [Tooltip("Nâng nhân vật và khung thoại lên bao nhiêu so với mép dưới. Số càng lớn càng cao.")]
        public float tipHeight = 110f;
        [SerializeField] private List<TutorialEntry> tutorials = new();

        public TutorialEntry Find(int level)
        {
            foreach (TutorialEntry entry in tutorials)
                if (entry.level == level) return entry;

            return null;
        }
    }
}
