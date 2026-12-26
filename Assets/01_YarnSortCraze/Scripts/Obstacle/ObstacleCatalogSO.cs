using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace YarnSortCraze
{
    [Serializable]
    public class ObstacleEntry
    {
        [Tooltip("Level đầu tiên có chướng ngại này. Bảng giới thiệu mở khi vào level đó.")]
        [Min(1)] public int level = 1;
        public Sprite picture;
        [ValueDropdown("@LocalizationKeys.All")] public string titleKey;
        [ValueDropdown("@LocalizationKeys.All")] public string descriptionKey;
    }

    [CreateAssetMenu(menuName = "Yarn Sort Craze/Obstacle/Obstacle Catalog", fileName = "ObstacleCatalogSO")]
    public class ObstacleCatalogSO : ScriptableObject
    {
        [SerializeField] private List<ObstacleEntry> obstacles = new();

        public ObstacleEntry Find(int level)
        {
            foreach (ObstacleEntry entry in obstacles)
                if (entry.level == level) return entry;

            return null;
        }
    }
}
