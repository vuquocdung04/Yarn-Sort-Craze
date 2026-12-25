using System;
using UnityEngine;
using UnityEngine.UI;

public class MergeTutorialBox : BaseBox, IPopupScale
{
    [SerializeField] private Button btnConfirm;
    [SerializeField] private Button btnClose;

    private Action onClosed;

    public override bool ShowsTopBar => false;

    public void Setup(Action closed) => onClosed = closed;

    protected override void Init()
    {
        btnConfirm.onClick.AddListener(Confirm);
        btnClose.onClick.AddListener(Confirm);
    }

    private void Confirm()
    {
        Close();
        onClosed?.Invoke();
        onClosed = null;
    }
}
