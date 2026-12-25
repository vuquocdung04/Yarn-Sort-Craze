using System;
using System.Collections.Generic;
using UnityEngine;

namespace YarnSortCraze
{
    [Serializable]
    public class ThemeEntry
    {
        [Tooltip("Số ghi ở \"theme\" trong file level.")]
        [Min(1)] public int id = 1;
        public Sprite background;
        [Tooltip("Mảng đậm dần ở đáy màn hình.")]
        public Sprite backgroundShade;
        public Sprite slot;
        public Sprite bottomBar;
        public Sprite boosterFrame;
        public Sprite roundButton;
    }

    [CreateAssetMenu(menuName = "Yarn Sort Craze/Theme/Theme Catalog", fileName = "ThemeCatalogSO")]
    public class ThemeCatalogSO : ScriptableObject
    {
        [SerializeField] private List<ThemeEntry> themes = new();

        public ThemeEntry Find(int id)
        {
            foreach (ThemeEntry entry in themes)
                if (entry.id == id) return entry;

            Debug.LogError($"[ThemeCatalogSO] Khong co bo mau '{id}'.", this);
            return null;
        }
    }
}
