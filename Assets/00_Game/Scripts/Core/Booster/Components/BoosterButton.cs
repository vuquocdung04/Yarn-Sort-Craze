using System;
using DG.Tweening;
using EventDispatcher;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BoosterButton : MonoBehaviour
{
    [SerializeField] private string id;
    [SerializeField] private Button button;

    [Header("States")]
    [SerializeField] private GameObject unlocked;
    [SerializeField] private GameObject locked;
    [SerializeField] private TMP_Text txtUnlockLevel;

    [Header("Count")]
    [SerializeField] private RectTransform icon;
    [SerializeField] private Image iconImage;
    [SerializeField] private GameObject countBadge;
    [SerializeField] private TMP_Text txtCount;
    [SerializeField] private GameObject addBadge;
    [SerializeField] private float receivePunch = 0.25f;
    [SerializeField] private float receiveDuration = 0.3f;
    [SerializeField] private float denyAngle = 14f;
    [SerializeField] private float denyDuration = 0.35f;

    private Action<BoosterEntry> onEmpty;
    private Action<BoosterButton> onUse;
    private int incoming;

    public BoosterEntry Entry { get; private set; }
    public bool IsNew { get; private set; }
    public bool IsUnlockLevel { get; private set; }
    public bool IsLocked { get; private set; }
    public RectTransform Icon => icon;

    private int Count => UseProfile.GetBoosterCount(id) - incoming;

    public void Init(BoosterCatalogSO catalog, int level, Action<BoosterEntry> empty, Action<BoosterButton> use)
    {
        Entry = catalog.Find(id);
        if (Entry == null) return;

        onEmpty = empty;
        onUse = use;
        IsNew = CheckNew(level);
        IsUnlockLevel = IsNew || level == Entry.unlockLevel;
        IsLocked = IsNew || level < Entry.unlockLevel;
        LocalizedTMP.Bind(txtUnlockLevel).SetKey(LocalizationKeys.UI_LEVEL_SHORT, Entry.unlockLevel);

        button.onClick.AddListener(OnClick);
        this.RegisterListener(EventID.CHANGE_BOOSTER, OnCountChanged);
        Refresh();
    }

    private void OnDestroy() => this.RemoveListener(EventID.CHANGE_BOOSTER, OnCountChanged);

    public void SetUsable(bool usable) => iconImage.overrideSprite = usable ? null : Entry.disabledIcon;

    public void Open()
    {
        IsNew = false;
        incoming = Entry.unlockAmount;
        UseProfile.SetBoosterCount(id, incoming);
        if (!GameConfigSO.Instance.Testing) UseProfile.SetBoosterOpened(id, true);
    }

    public void Receive()
    {
        incoming--;
        IsLocked = false;
        Refresh();
        Punch();
    }

    public void Spend()
    {
        UseProfile.SetBoosterCount(id, UseProfile.GetBoosterCount(id) - 1);
        Refresh();
        Punch();
    }

    public void Deny()
    {
        icon.DOKill(true);
        icon.DOPunchRotation(new Vector3(0f, 0f, denyAngle), denyDuration, 8, 0.5f).SetLink(gameObject);
    }

    private bool CheckNew(int level)
    {
        if (GameConfigSO.Instance.Testing) return level == Entry.unlockLevel;
        return level >= Entry.unlockLevel && !UseProfile.IsBoosterOpened(id);
    }

    private void OnCountChanged(object _) => Refresh();

    private void Refresh()
    {
        unlocked.SetActive(!IsLocked);
        locked.SetActive(IsLocked);
        countBadge.SetActive(Count > 0);
        addBadge.SetActive(Count <= 0);
        txtCount.SetText("{0}", Count);
    }

    private void Punch()
    {
        icon.DOKill(true);
        icon.DOPunchScale(Vector3.one * receivePunch, receiveDuration, 6, 0.6f).SetLink(gameObject);
    }

    private void OnClick()
    {
        if (IsLocked) ToastManager.Instance.ShowToast(LocalizationManager.Get(LocalizationKeys.TOAST_UNLOCK_AT_LEVEL, Entry.unlockLevel));
        else if (Count <= 0) onEmpty?.Invoke(Entry);
        else onUse?.Invoke(this);
    }
}
