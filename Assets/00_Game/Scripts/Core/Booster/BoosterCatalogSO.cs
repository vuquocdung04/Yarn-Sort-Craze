using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

[Serializable]
public class BoosterEntry
{
    public string id;

    [Tooltip("Level bắt đầu dùng được. Để 1 là mở ngay từ đầu.")]
    [Min(1)] public int unlockLevel = 1;
}

[CreateAssetMenu(menuName = "Base/Booster/Booster Catalog", fileName = "BoosterCatalogSO")]
public class BoosterCatalogSO : ScriptableObject
{
    [TableList(AlwaysExpanded = true)]
    [SerializeField] private List<BoosterEntry> boosters = new();

    public BoosterEntry Find(string id)
    {
        foreach (BoosterEntry entry in boosters)
            if (entry.id == id) return entry;

        Debug.LogError($"[BoosterCatalogSO] Khong co booster '{id}'.", this);
        return null;
    }
}
