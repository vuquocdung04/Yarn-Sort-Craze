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

    [Tooltip("Số booster tặng khi mở khoá. Màn mở khoá cho đúng bấy nhiêu icon bay vào nút.")]
    [Min(1)] public int unlockAmount = 3;

    [Header("Hiển thị")]
    [ValueDropdown("@LocalizationKeys.All")] public string titleKey;
    [ValueDropdown("@LocalizationKeys.All")] public string descriptionKey;
    [Tooltip("Hình lớn, dùng ở popup mua và màn mở khoá.")]
    public Sprite icon;
    [Tooltip("Hình xám trên nút khi booster chưa có gì để tác động.")]
    public Sprite disabledIcon;

    [Header("Mua")]
    [Min(0)] public int price = 700;
    [Min(1)] public int buyAmount = 1;
    [Tooltip("Số booster nhận được khi xem quảng cáo.")]
    [Min(1)] public int adAmount = 1;
}

[CreateAssetMenu(menuName = "Base/Booster/Booster Catalog", fileName = "BoosterCatalogSO")]
public class BoosterCatalogSO : ScriptableObject
{
    [ListDrawerSettings(ListElementLabelName = "id")]
    [SerializeField] private List<BoosterEntry> boosters = new();

    public IReadOnlyList<BoosterEntry> Boosters => boosters;

    public BoosterEntry Find(string id)
    {
        foreach (BoosterEntry entry in boosters)
            if (entry.id == id) return entry;

        Debug.LogError($"[BoosterCatalogSO] Khong co booster '{id}'.", this);
        return null;
    }
}
