using System;
using Spine.Unity;
using TMPro;
using UnityEngine;
using YarnSortCraze;

public class ReviveBox : PurchaseBox
{
    [Header("Guide")]
    [SerializeField] private SkeletonGraphic guide;
    [SpineAnimation(dataField: "guide")] [SerializeField] private string guideAnimation = "clear_2_A";

    [Header("Revive")]
    [SerializeField] private TMP_Text txtCoinClear;
    [SerializeField] private TMP_Text txtAdClear;

    private Action<int> onRevive;
    private Action onGiveUp;
    private int coinSpools;
    private int adSpools;

    public void Setup(GamePlayConfigSO config, Action<int> revive, Action giveUp)
    {
        onRevive = revive;
        onGiveUp = giveUp;
        coinSpools = config.reviveCoinSpools;
        adSpools = config.reviveAdSpools;

        LocalizedTMP.Bind(txtCoinClear).SetKey(LocalizationKeys.REVIVE_CLEAR, coinSpools);
        LocalizedTMP.Bind(txtAdClear).SetKey(LocalizationKeys.REVIVE_CLEAR, adSpools);
        SetPrice(config.reviveCoinPrice);
    }

    protected override void InitState()
    {
        base.InitState();
        guide.Initialize(false);
        guide.AnimationState.SetAnimation(0, guideAnimation, true);
    }

    protected override void OnPurchased(bool byAd) => onRevive?.Invoke(byAd ? adSpools : coinSpools);

    protected override void OnDeclined() => onGiveUp?.Invoke();
}
