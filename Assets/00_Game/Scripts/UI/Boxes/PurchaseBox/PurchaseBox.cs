using System;
using EventDispatcher;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class PurchaseBox : BaseBox, IPopupScale
{
    [Header("Purchase")]
    [SerializeField] private Button btnCoin;
    [SerializeField] private TMP_Text txtPrice;
    [SerializeField] private Button btnAd;
    [SerializeField] private Button btnClose;
    [SerializeField] private string purchasedSound;

    public Action<Action<bool>> RequestAd;

    private int price;

    protected abstract void OnPurchased(bool byAd);

    protected abstract void OnDeclined();

    protected void SetPrice(int coinPrice)
    {
        price = coinPrice;
        txtPrice.SetText("{0}", price);
    }

    protected override void Init()
    {
        btnCoin.onClick.AddListener(OnClickCoin);
        btnAd.onClick.AddListener(OnClickAd);
        btnClose.onClick.AddListener(Decline);
    }

    protected override void InitState() => SetButtons(true);

    private void SetButtons(bool interactable)
    {
        btnCoin.interactable = interactable;
        btnAd.interactable = interactable;
        btnClose.interactable = interactable;
    }

    private void OnClickCoin()
    {
        if (UseProfile.Coin < price)
        {
            ToastManager.Instance.ShowToast(LocalizationManager.Get(LocalizationKeys.TOAST_NOT_ENOUGH_COINS));
            return;
        }

        UseProfile.Coin -= price;
        this.PostEvent(EventID.CHANGE_COIN);
        Purchase(false);
    }

    private void OnClickAd()
    {
        SetButtons(false);

        if (RequestAd == null) OnAdResult(true);
        else RequestAd(OnAdResult);
    }

    private void OnAdResult(bool success)
    {
        if (success) Purchase(true);
        else SetButtons(true);
    }

    private void Purchase(bool byAd)
    {
        SetButtons(false);
        AudioManager.Sfx(purchasedSound);
        Close();
        OnPurchased(byAd);
    }

    private void Decline()
    {
        SetButtons(false);
        Close();
        OnDeclined();
    }
}
