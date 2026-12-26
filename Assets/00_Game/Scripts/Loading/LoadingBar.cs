using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingBar : MonoBehaviour
{
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text txtPercent;

    private float fullWidth;
    private float minWidth;
    private int shownPercent = -1;

    public float Progress { get; private set; }

    public void Init()
    {
        fullWidth = fill.rectTransform.rect.width;
        minWidth = fill.sprite != null ? fill.sprite.border.x + fill.sprite.border.z : 0f;
        Show(0f);
    }

    public void Show(float progress)
    {
        this.DOKill();
        SetProgress(progress);
    }

    public void Fill(float progress, float duration)
    {
        this.DOKill();
        DOVirtual.Float(Progress, Mathf.Max(Progress, progress), duration, SetProgress)
            .SetEase(Ease.OutSine).SetUpdate(true).SetTarget(this).SetLink(gameObject);
    }

    private void SetProgress(float progress)
    {
        Progress = progress;
        fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Lerp(minWidth, fullWidth, progress));

        int percent = Mathf.FloorToInt(progress * 100f);
        if (percent == shownPercent || txtPercent == null) return;

        shownPercent = percent;
        txtPercent.SetText("{0}%", percent);
    }
}
