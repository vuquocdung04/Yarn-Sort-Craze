using System;
using DG.Tweening;
using EventDispatcher;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YarnSortCraze;

public class LevelCompleteBox : BaseBox
{
    [Header("Title")]
    [SerializeField] private SkeletonGraphic title;
    [SpineAnimation(dataField: "title")] [SerializeField] private string appearAnimation = "appear";
    [SpineAnimation(dataField: "title")] [SerializeField] private string idleAnimation = "idle";

    [Header("Picture")]
    [SerializeField] private YarnPreview preview;
    [SerializeField] private RectTransform picture;
    [SerializeField] private Image flare;
    [SerializeField] private float flareDegreesPerSecond = 20f;
    [SerializeField] private ParticleFx sparkle;

    [Header("Fireworks")]
    [SerializeField] private FireworkShow fireworks;

    [Header("Win Streak")]
    [SerializeField] private StreakBar streakBar;
    [SerializeField] private StreakFlame claimFlame;
    [SerializeField] private int boostCoins = 5;
    [SerializeField] private float boostDuration = 0.4f;

    [Header("Buttons")]
    [SerializeField] private Button btnDouble;
    [SerializeField] private RectTransform doubleRoot;
    [SerializeField] private RectTransform doubleIcon;
    [SerializeField] private TMP_Text txtDouble;
    [SerializeField] private Button btnClaim;
    [SerializeField] private RectTransform claimRoot;
    [SerializeField] private RectTransform claimIcon;
    [SerializeField] private TMP_Text txtClaim;
    [SerializeField] private CoinFlight coinFlight;

    [Header("Timing")]
    [SerializeField] private float pictureDelay = 0.35f;
    [SerializeField] private float pictureDuration = 0.45f;
    [SerializeField] private float streakDelay = 0.75f;
    [SerializeField] private float streakDuration = 0.3f;
    [SerializeField] private float buttonDelay = 1.2f;
    [SerializeField] private float buttonStagger = 0.2f;
    [SerializeField] private float buttonDuration = 0.35f;
    [SerializeField] private float breathScale = 1.05f;
    [SerializeField] private float breathDuration = 0.7f;
    [SerializeField] private float leaveDelay = 0.4f;

    public Action<Action<bool>> RequestDouble;

    private Action onNext;
    private Transform coinTarget;
    private int streak;
    private int baseCoin;
    private int streakMultiplier;
    private int adMultiplier;
    private bool settled;
    private Sequence intro;
    private Tween spin;
    private Tween breath;
    private Tween boost;

    private int Coin => baseCoin * streakMultiplier;

    public void Setup(LevelData level, YarnColorCatalogSO colors, GamePlayConfigSO config, int winStreak, Transform coinIcon, Action next)
    {
        onNext = next;
        coinTarget = coinIcon;
        streak = winStreak;
        baseCoin = config.winCoin;
        streakMultiplier = config.StreakMultiplier(streak);
        adMultiplier = config.winAdMultiplier;

        streakBar.Init(config);
        claimFlame.SetStep(streak, config.CountStreakReached(streak));
        preview.Init(level, colors);
    }

    protected override void Init()
    {
        btnClaim.onClick.AddListener(OnClickClaim);
        btnDouble.onClick.AddListener(OnClickDouble);
        mainPanel.gameObject.SetActive(false);
    }

    protected override void InitState()
    {
        Kill();
        mainPanel.gameObject.SetActive(true);

        settled = false;
        ShowCoins(1f);
        streakBar.SetStep(streak - 1);
        streakBar.transform.localScale = Vector3.zero;

        picture.localScale = Vector3.zero;
        doubleRoot.localScale = Vector3.zero;
        claimRoot.localScale = Vector3.zero;
        flare.rectTransform.localScale = Vector3.zero;
        flare.rectTransform.localRotation = Quaternion.identity;
        SetButtons(false);

        title.Initialize(false);
        title.AnimationState.SetAnimation(0, appearAnimation, false);
        title.AnimationState.AddAnimation(0, idleAnimation, true, 0f);
        fireworks.Play();
        AudioManager.Sfx(AudioKeys.LEVEL_COMPLETE);

        spin = flare.rectTransform.DORotate(new Vector3(0f, 0f, -360f), 360f / flareDegreesPerSecond, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear).SetLoops(-1).SetLink(gameObject);

        intro = DOTween.Sequence().SetLink(gameObject);
        intro.Insert(pictureDelay, picture.DOScale(1f, pictureDuration).SetEase(Ease.OutBack));
        intro.Insert(pictureDelay, flare.rectTransform.DOScale(1f, pictureDuration).SetEase(Ease.OutCubic));
        intro.InsertCallback(pictureDelay + pictureDuration * 0.5f, sparkle.Play);
        intro.Insert(streakDelay, streakBar.transform.DOScale(1f, streakDuration).SetEase(Ease.OutBack));
        intro.InsertCallback(streakDelay + streakDuration, RaiseStreak);
        intro.InsertCallback(buttonDelay, EnableButtons);
        intro.Insert(buttonDelay, doubleRoot.DOScale(1f, buttonDuration).SetEase(Ease.OutBack));
        intro.Insert(buttonDelay + buttonStagger, claimRoot.DOScale(1f, buttonDuration).SetEase(Ease.OutBack));
        intro.AppendCallback(StartBreath);
    }

    protected override void OnDestroy()
    {
        Kill();
        base.OnDestroy();
    }

    private void EnableButtons() => SetButtons(true);

    private void SetButtons(bool interactable)
    {
        btnDouble.interactable = interactable;
        btnClaim.interactable = interactable;
    }

    private void StartBreath()
    {
        breath = doubleRoot.DOScale(breathScale, breathDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    private void RaiseStreak() => streakBar.Raise(streak, BoostCoins);

    private void BoostCoins()
    {
        if (settled || streakMultiplier <= 1) return;

        Vector3 from = streakBar.ReachedMark.position;
        coinFlight.Play(boostCoins, from, doubleIcon, null, null);
        coinFlight.Play(boostCoins, from, claimIcon, CountUpCoins, null);
    }

    private void CountUpCoins()
    {
        if (settled) return;

        boost = DOVirtual.Float(1f, streakMultiplier, boostDuration, ShowCoins).SetLink(gameObject);
    }

    private void SettleCoins()
    {
        settled = true;
        boost?.Kill();
        ShowCoins(streakMultiplier);
    }

    private void ShowCoins(float multiplier)
    {
        int amount = Mathf.RoundToInt(baseCoin * multiplier);
        txtClaim.SetText("{0}", amount);
        txtDouble.SetText("{0}", amount * adMultiplier);
    }

    private void OnClickClaim()
    {
        SetButtons(false);
        SettleCoins();
        Claim(Coin, claimRoot);
    }

    private void OnClickDouble()
    {
        SetButtons(false);
        SettleCoins();

        if (RequestDouble == null) OnDoubleResult(true);
        else RequestDouble(OnDoubleResult);
    }

    private void OnDoubleResult(bool success)
    {
        if (success) Claim(Coin * adMultiplier, doubleRoot);
        else SetButtons(true);
    }

    private void Claim(int amount, Transform from)
    {
        UseProfile.Coin += amount;
        coinFlight.Play(amount, from.position, coinTarget, PostCoinChanged, Leave);
    }

    private void PostCoinChanged() => this.PostEvent(EventID.CHANGE_COIN);

    private void Leave() => DOVirtual.DelayedCall(leaveDelay, () => onNext?.Invoke()).SetLink(gameObject);

    private void Kill()
    {
        intro?.Kill();
        spin?.Kill();
        breath?.Kill();
        boost?.Kill();
    }
}
