using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BoosterUnlockBox : BaseBox
{
    [Header("Showcase")]
    [SerializeField] private CanvasGroup showcase;
    [SerializeField] private RectTransform title;
    [SerializeField] private RectTransform glowRoot;
    [SerializeField] private ParticleFx glow;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text txtAmount;
    [SerializeField] private TMP_Text txtName;
    [SerializeField] private TMP_Text txtDescription;
    [SerializeField] private TMP_Text txtTap;
    [SerializeField] private Button btnTap;
    [SerializeField] private string amountFormat = "x{0}";

    [Header("Showcase Timing")]
    [SerializeField] private float popDelay = 0.1f;
    [SerializeField] private float popStagger = 0.12f;
    [SerializeField] private float popDuration = 0.4f;
    [SerializeField] private float tapDelay = 0.9f;
    [SerializeField] private float blinkDuration = 0.7f;
    [SerializeField] private float hideDuration = 0.2f;

    [Header("Gifts")]
    [SerializeField] private RectTransform giftLayer;
    [SerializeField] private BoosterGift giftPrefab;
    [SerializeField] private float spread = 230f;
    [SerializeField] private float stagger = 0.12f;
    [SerializeField] private float arc = 0.2f;
    [SerializeField] private float dimDelay = 0.6f;
    [SerializeField] private float leaveDelay = 0.4f;
    [SerializeField] private ParticleFx landFx;
    [SerializeField] private float landFxPixelsPerUnit = 100f;

    [Header("Audio")]
    [SerializeField] private string showSound;
    [SerializeField] private string tapSound;
    [SerializeField] private string landSound;

    private BoosterButton button;
    private Action onClosed;
    private Sequence intro;
    private Tween blink;
    private int flying;

    public override bool ShowsTopBar => false;

    public void Setup(BoosterButton boosterButton, Action closed)
    {
        button = boosterButton;
        onClosed = closed;

        BoosterEntry booster = button.Entry;
        icon.sprite = booster.icon;
        LocalizedTMP.Bind(txtName).SetKey(booster.titleKey);
        LocalizedTMP.Bind(txtDescription).SetKey(booster.descriptionKey);
        txtAmount.SetText(amountFormat, booster.unlockAmount);
    }

    protected override void Init() => btnTap.onClick.AddListener(Release);

    protected override void InitState()
    {
        Kill();
        AudioManager.Sfx(showSound);

        btnTap.interactable = false;
        showcase.alpha = 1f;
        icon.enabled = true;
        txtTap.alpha = 0f;

        intro = DOTween.Sequence().SetLink(gameObject);
        Pop(title, 0);
        Pop(glowRoot, 1);
        Pop(icon.rectTransform, 1);
        Pop(txtAmount.rectTransform, 2);
        Pop(txtName.rectTransform, 3);
        Pop(txtDescription.rectTransform, 4);
        intro.InsertCallback(popDelay + popStagger, glow.Play);
        intro.InsertCallback(tapDelay, WaitTap);
    }

    protected override void OnDestroy()
    {
        Kill();
        base.OnDestroy();
    }

    private void Pop(RectTransform item, int order)
    {
        item.localScale = Vector3.zero;
        intro.Insert(popDelay + popStagger * order, item.DOScale(1f, popDuration).SetEase(Ease.OutBack));
    }

    private void WaitTap()
    {
        btnTap.interactable = true;
        blink = txtTap.DOFade(1f, blinkDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    private void Release()
    {
        Kill();
        AudioManager.Sfx(tapSound);

        btnTap.interactable = false;
        icon.enabled = false;
        button.Open();

        intro = DOTween.Sequence().SetLink(gameObject);
        intro.Append(showcase.DOFade(0f, hideDuration));
        intro.Join(glowRoot.DOScale(0f, hideDuration).SetEase(Ease.OutQuad));
        intro.AppendCallback(glow.Stop);
        intro.InsertCallback(dimDelay, PopupManager.HideBackdrop);

        flying = button.Entry.unlockAmount;
        for (int i = 0; i < flying; i++) Send(i, flying);
    }

    private void Send(int index, int count)
    {
        Vector3 center = icon.transform.position;
        Vector3 offset = count > 1 ? Quaternion.Euler(0f, 0f, 360f * index / count) * Vector3.up * spread : Vector3.zero;
        Vector3 scatter = center + giftLayer.TransformVector(offset);
        Vector3 way = button.Icon.position - scatter;
        Vector3 bend = scatter + way * 0.5f + Quaternion.AngleAxis(90f, giftLayer.forward) * way * arc;

        BoosterGift gift = Instantiate(giftPrefab, giftLayer);
        gift.Init(icon.sprite, center);
        gift.Fly(scatter, bend, button.Icon, stagger * index, Land);
    }

    private void Land()
    {
        button.Receive();
        AudioManager.Sfx(landSound);

        ParticleFx fx = SimplePool2.Spawn(landFx, button.Icon.position, giftLayer.rotation);
        fx.transform.localScale = Vector3.one * (giftLayer.lossyScale.x * landFxPixelsPerUnit);
        fx.PlayPooled();

        flying--;
        if (flying == 0) DOVirtual.DelayedCall(leaveDelay, Leave).SetLink(gameObject);
    }

    private void Leave()
    {
        Close();
        onClosed?.Invoke();
    }

    private void Kill()
    {
        intro?.Kill();
        blink?.Kill();
    }
}
