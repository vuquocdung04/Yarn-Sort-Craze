using System;
using System.Collections.Generic;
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
        [TextArea] public string tip;
    }

    [CreateAssetMenu(menuName = "Yarn Sort Craze/Tutorial/Tutorial Catalog", fileName = "TutorialCatalogSO")]
    public class TutorialCatalogSO : ScriptableObject
    {
        [SerializeField] private List<TutorialEntry> tutorials = new();

        public TutorialEntry Find(int level)
        {
            foreach (TutorialEntry entry in tutorials)
                if (entry.level == level) return entry;

            return null;
        }
    }
}
