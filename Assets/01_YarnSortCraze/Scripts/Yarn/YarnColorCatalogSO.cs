using System;
using System.Collections.Generic;
using UnityEngine;

namespace YarnSortCraze
{
    [Serializable]
    public class YarnColorEntry
    {
        public string id;
        public Color color = Color.white;
        public Material material;
        public Material outlineMaterial;
    }

    [CreateAssetMenu(menuName = "Yarn Sort Craze/Yarn/Yarn Color Catalog", fileName = "YarnColorCatalogSO")]
    public class YarnColorCatalogSO : ScriptableObject
    {
        [SerializeField] private List<YarnColorEntry> colors = new();

        public YarnColorEntry Find(string id)
        {
            foreach (YarnColorEntry entry in colors)
                if (entry.id == id) return entry;

            Debug.LogError($"[YarnColorCatalogSO] Khong co mau '{id}'.", this);
            return null;
        }
    }
}
