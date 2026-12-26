using System;
using TMPro;
using UnityEngine;

public class ExtraSlotBox : PurchaseBox
{
    private const int AMOUNT = 1;

    [Header("Slot")]
    [SerializeField] private TMP_Text txtAdAmount;

    private Action onUnlocked;
    private Action onClosed;

    public void Setup(int price, Action unlocked, Action closed)
    {
        onUnlocked = unlocked;
        onClosed = closed;
        LocalizedTMP.Bind(txtAdAmount).SetKey(LocalizationKeys.UI_GET_AMOUNT, AMOUNT);
        SetPrice(price);
    }

    protected override void OnPurchased(bool byAd)
    {
        onUnlocked?.Invoke();
        onClosed?.Invoke();
    }

    protected override void OnDeclined() => onClosed?.Invoke();
}
