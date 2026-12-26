using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LanguageItem : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image background;
    [SerializeField] private TMP_Text txtName;

    [Header("Selected")]
    [SerializeField] private Sprite selectedSprite;
    [SerializeField] private Material selectedMaterial;

    [Header("Normal")]
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Material normalMaterial;

    private Action<LanguageItem> onClick;

    public string Language { get; private set; }
    public RectTransform Rect => (RectTransform)transform;

    public void Init(string language, Action<LanguageItem> click)
    {
        Language = language;
        onClick = click;

        string nativeName = LocalizationManager.GetIn(language, LocalizationKeys.UI_LANGUAGE_NAME);
        bool rightToLeft = LocalizationManager.IsRightToLeftLanguage(language);
        txtName.isRightToLeftText = rightToLeft;
        txtName.text = rightToLeft ? ArabicText.Shape(nativeName) : nativeName;

        button.onClick.AddListener(OnClick);
    }

    public void SetSelected(bool selected)
    {
        background.sprite = selected ? selectedSprite : normalSprite;
        txtName.fontSharedMaterial = selected ? selectedMaterial : normalMaterial;
    }

    private void OnClick() => onClick?.Invoke(this);
}
