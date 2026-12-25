using System;
using System.Collections.Generic;
using UnityEngine;

namespace YarnSortCraze
{
    [Serializable]
    public class ObstacleEntry
    {
        [Tooltip("Level đầu tiên có chướng ngại này. Bảng giới thiệu mở khi vào level đó.")]
        [Min(1)] public int level = 1;
        public Sprite picture;
        public string title;
        [TextArea] public string description;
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
