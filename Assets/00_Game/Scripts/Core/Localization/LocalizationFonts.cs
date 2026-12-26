using TMPro;
using UnityEngine;

public static class LocalizationFonts
{
    private static LocalizationFontCatalogSO catalog;
    private static TMP_FontAsset font;
    private static string language;

    public static TMP_FontAsset Current
    {
        get
        {
            if (language == LocalizationManager.Language) return font;

            language = LocalizationManager.Language;
            if (catalog == null) catalog = Resources.Load<LocalizationFontCatalogSO>(LocalizationFontCatalogSO.RESOURCE_PATH);
            font = catalog != null ? catalog.Load(language) : null;
            return font;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        catalog = null;
        font = null;
        language = null;
    }
}
