using System;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelFailedBox : BaseBox, IPopupScale
{
    [Header("Title")]
    [SerializeField] private SkeletonGraphic title;
    [SpineAnimation(dataField: "title")] [SerializeField] private string appearAnimation = "appear";
    [SpineAnimation(dataField: "title")] [SerializeField] private string idleAnimation = "idle";

    [Header("Glow")]
    [SerializeField] private RectTransform glowRoot;
    [SerializeField] private ParticleFx glow;

    [Header("Progress")]
    [SerializeField] private RectTransform progressRoot;
    [SerializeField] private RectTransform progressFill;
    [SerializeField] private TMP_Text txtProgress;
    [SerializeField] private float fillMinWidth = 60f;
    [SerializeField] private float fillMaxWidth = 279f;

    [Header("Heart")]
    [SerializeField] private RectTransform heart;
    [SerializeField] private float heartShakeAngle = 8f;
    [SerializeField] private float heartShakeDuration = 0.6f;

    [Header("Restart")]
    [SerializeField] private Button btnRestart;
    [SerializeField] private RectTransform restartRoot;

    [Header("Timing")]
    [SerializeField] private float popDelay = 0.25f;
    [SerializeField] private float stagger = 0.15f;
    [SerializeField] private float popDuration = 0.4f;
    [SerializeField] private float countDuration = 0.6f;

    private Action onRestart;
    private float progress;
    private Sequence intro;

    public override bool ShowsTopBar => false;

    public void Setup(float levelProgress, Action restart)
    {
        progress = levelProgress;
        onRestart = restart;
    }

    protected override void Init() => btnRestart.onClick.AddListener(Restart);

    protected override void InitState()
    {
        intro?.Kill();
        btnRestart.interactable = true;
        AudioManager.Sfx(AudioKeys.LEVEL_FAILED);

        title.Initialize(false);
        title.AnimationState.SetAnimation(0, appearAnimation, false);
        title.AnimationState.AddAnimation(0, idleAnimation, true, 0f);

        ShowProgress(0f);
        heart.localRotation = Quaternion.identity;
        glowRoot.localScale = Vector3.zero;

        intro = DOTween.Sequence().SetLink(gameObject);
        Pop(heart, 0);
        Pop(progressRoot, 1);
        Pop(restartRoot, 2);
        intro.InsertCallback(popDelay, glow.Play);
        intro.Insert(popDelay, glowRoot.DOScale(1f, popDuration).SetEase(Ease.OutCubic));
        intro.Insert(popDelay + popDuration, heart.DOPunchRotation(new Vector3(0f, 0f, heartShakeAngle), heartShakeDuration, 6, 0.5f));
        intro.Insert(popDelay + stagger, DOVirtual.Float(0f, progress, countDuration, ShowProgress).SetEase(Ease.OutQuad));
    }

    protected override void OnDestroy()
    {
        intro?.Kill();
        base.OnDestroy();
    }

    private void Pop(RectTransform item, int order)
    {
        item.localScale = Vector3.zero;
        intro.Insert(popDelay + stagger * order, item.DOScale(1f, popDuration).SetEase(Ease.OutBack));
    }

    private void ShowProgress(float value)
    {
        txtProgress.SetText("{0}%", Mathf.FloorToInt(value * 100f));
        progressFill.gameObject.SetActive(value > 0f);

        Vector2 size = progressFill.sizeDelta;
        size.x = Mathf.Lerp(fillMinWidth, fillMaxWidth, value);
        progressFill.sizeDelta = size;
    }

    private void Restart()
    {
        btnRestart.interactable = false;
        onRestart?.Invoke();
    }
}
