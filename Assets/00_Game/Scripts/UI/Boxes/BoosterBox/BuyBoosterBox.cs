using System;
using EventDispatcher;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuyBoosterBox : PurchaseBox
{
    [Header("Booster")]
    [SerializeField] private TMP_Text txtTitle;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text txtAmount;
    [SerializeField] private TMP_Text txtDescription;
    [SerializeField] private TMP_Text txtAdAmount;
    [SerializeField] private string amountFormat = "x{0}";

    private BoosterEntry booster;
    private Action onClosed;

    public void Setup(BoosterEntry entry, Action closed)
    {
        booster = entry;
        onClosed = closed;

        LocalizedTMP.Bind(txtTitle).SetKey(entry.titleKey);
        icon.sprite = entry.icon;
        LocalizedTMP.Bind(txtDescription).SetKey(entry.descriptionKey);
        txtAmount.SetText(amountFormat, entry.buyAmount);
        LocalizedTMP.Bind(txtAdAmount).SetKey(LocalizationKeys.UI_GET_AMOUNT, entry.adAmount);
        SetPrice(entry.price);
    }

    protected override void OnPurchased(bool byAd)
    {
        int amount = byAd ? booster.adAmount : booster.buyAmount;
        UseProfile.SetBoosterCount(booster.id, UseProfile.GetBoosterCount(booster.id) + amount);
        this.PostEvent(EventID.CHANGE_BOOSTER);
        onClosed?.Invoke();
    }

    protected override void OnDeclined() => onClosed?.Invoke();
}
