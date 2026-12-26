using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

[Serializable]
public class LocalizationFontEntry
{
    [ValueDropdown(nameof(Languages), AppendNextDrawer = true)]
    public string language;

    [Tooltip("Tên file font TMP trong thư mục Resources/" + LocalizationFontCatalogSO.FONT_FOLDER + ". Chỉ font của ngôn ngữ đang dùng mới được load.")]
    public string font;

    private static IEnumerable<string> Languages() => LocalizationManager.Languages;
}

[CreateAssetMenu(menuName = "Base/Localization/Localization Font Catalog", fileName = "LocalizationFontCatalogSO")]
public class LocalizationFontCatalogSO : ScriptableObject
{
    public const string RESOURCE_PATH = "LocalizationFontCatalogSO";
    public const string FONT_FOLDER = "LanguageFonts";

    [Tooltip("Ngôn ngữ không có trong danh sách thì chữ giữ font gốc. Chữ font gốc không có thì mượn font của máy.")]
    [SerializeField, TableList(AlwaysExpanded = true)] private List<LocalizationFontEntry> fonts = new();

    public TMP_FontAsset Load(string language)
    {
        foreach (LocalizationFontEntry entry in fonts)
        {
            if (entry.language != language) continue;

            TMP_FontAsset font = Resources.Load<TMP_FontAsset>($"{FONT_FOLDER}/{entry.font}");
            if (font == null) Debug.LogError($"[Localization] Không tìm thấy font '{entry.font}' của {language}.", this);
            return font;
        }

        return null;
    }
}
