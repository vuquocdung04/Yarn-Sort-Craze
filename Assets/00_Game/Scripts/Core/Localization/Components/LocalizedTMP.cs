using System.Collections.Generic;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

[RequireComponent(typeof(TMP_Text))]
public class LocalizedTMP : MonoBehaviour
{
    private static readonly List<OTL_FeatureTag> NoFeatures = new();
    private static readonly List<OTL_FeatureTag> MarkFeatures = new() { OTL_FeatureTag.kern, OTL_FeatureTag.mark, OTL_FeatureTag.mkmk };

    [SerializeField, ValueDropdown(nameof(Keys), AppendNextDrawer = true)]
    private string key;

    [SerializeField] private bool upperCase;

    private TMP_Text label;
    private object[] args;
    private TMP_FontAsset ownFont;
    private Material ownMaterial;
    private List<OTL_FeatureTag> ownFeatures;

    public string Key => key;

    private TMP_Text Label
    {
        get
        {
            if (label == null) label = GetComponent<TMP_Text>();
            return label;
        }
    }

    public static LocalizedTMP Bind(TMP_Text text) =>
        text.TryGetComponent(out LocalizedTMP localized) ? localized : text.gameObject.AddComponent<LocalizedTMP>();

    private void OnEnable()
    {
        LocalizationManager.LanguageChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        LocalizationManager.LanguageChanged -= Refresh;
    }

    public void SetKey(string newKey, params object[] newArgs)
    {
        key = newKey;
        args = newArgs;
        Refresh();
    }

    public void SetArgs(params object[] newArgs)
    {
        args = newArgs;
        Refresh();
    }

    public void SetText(string text)
    {
        key = null;
        Show(text);
    }

    public void Refresh()
    {
        if (string.IsNullOrEmpty(key)) return;

        string text = LocalizationManager.Get(key, args);
        Show(upperCase ? text.ToUpperInvariant() : text);
    }

    private void Show(string text)
    {
        ApplyFont(LocalizationFonts.Current);

        bool rightToLeft = LocalizationManager.IsRightToLeft;
        Label.isRightToLeftText = rightToLeft;
        Label.fontFeatures = rightToLeft ? NoFeatures : ThaiText.IsActive ? MarkFeatures : ownFeatures;
        Label.text = Shape(text);
    }

    private static string Shape(string text)
    {
        if (LocalizationManager.IsRightToLeft) return ArabicText.Shape(text);
        return ThaiText.IsActive ? ThaiText.Shape(text) : text;
    }

    private void ApplyFont(TMP_FontAsset font)
    {
        if (ownFont == null)
        {
            ownFont = Label.font;
            ownMaterial = Label.fontSharedMaterial;
            ownFeatures = Label.fontFeatures;
        }

        Label.font = font != null ? font : ownFont;
        Label.fontSharedMaterial = font != null ? TMP_MaterialManager.GetFallbackMaterial(ownMaterial, font.material) : ownMaterial;
    }

    private static IEnumerable<string> Keys() => LocalizationKeys.All;
}
