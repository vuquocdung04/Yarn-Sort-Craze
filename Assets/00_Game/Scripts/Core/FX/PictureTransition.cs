using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class PictureTransition : SceneTransition
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image picture;
    [SerializeField] private AspectRatioFitter fitter;
    [SerializeField, Min(0f)] private float minShowDuration = 0.5f;
    [SerializeField] private Ease coverEase = Ease.OutQuad;
    [SerializeField] private Ease revealEase = Ease.InOutQuad;

    private float coveredTime;

    private void OnDestroy() => DOTween.Kill(this);

    public override void Prepare()
    {
        DOTween.Kill(this);

        Rect rect = picture.sprite.rect;
        fitter.aspectRatio = rect.width / rect.height;
        canvas.enabled = true;
        canvasGroup.blocksRaycasts = true;
    }

    public override void Hide()
    {
        DOTween.Kill(this);

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvas.enabled = false;
    }

    public override void SetCovered()
    {
        if (canvasGroup.alpha >= 1f) return;

        canvasGroup.alpha = 1f;
        coveredTime = Time.unscaledTime;
    }

    public override async Awaitable Cover(float duration)
    {
        await Fade(1f, duration, coverEase);
        coveredTime = Time.unscaledTime;
    }

    public override async Awaitable Reveal(float duration)
    {
        await AwaitableEx.WaitRealtimeAsync(coveredTime + minShowDuration - Time.unscaledTime, destroyCancellationToken);
        await Fade(0f, duration, revealEase);
    }

    private Awaitable Fade(float alpha, float duration, Ease ease)
    {
        return canvasGroup.DOFade(alpha, duration)
            .SetEase(ease)
            .SetUpdate(true)
            .SetTarget(this)
            .ToAwaitable(destroyCancellationToken);
    }
}
