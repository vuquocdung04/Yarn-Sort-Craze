using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LanguageBox : BaseBox, IPopupScale
{
    [Header("Languages")]
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private LanguageItem itemPrefab;

    private readonly List<LanguageItem> items = new();

    public override bool ShowsTopBar => false;

    protected override void Init()
    {
        foreach (string language in LocalizationManager.Languages)
        {
            LanguageItem item = Instantiate(itemPrefab, scroll.content);
            item.Init(language, Select);
            items.Add(item);
        }
    }

    protected override void InitState()
    {
        Refresh();
        ScrollToCurrent();
    }

    private void Select(LanguageItem item)
    {
        LocalizationManager.SetLanguage(item.Language);
        Refresh();
    }

    private void Refresh()
    {
        foreach (LanguageItem item in items) item.SetSelected(item.Language == LocalizationManager.Language);
    }

    private void ScrollToCurrent()
    {
        LanguageItem current = items.Find(item => item.Language == LocalizationManager.Language);
        if (current == null) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);

        float viewHeight = scroll.viewport.rect.height;
        float hidden = Mathf.Max(0f, scroll.content.rect.height - viewHeight);
        float centered = -current.Rect.anchoredPosition.y - viewHeight * 0.5f;

        scroll.StopMovement();
        scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, Mathf.Clamp(centered, 0f, hidden));
    }
}
