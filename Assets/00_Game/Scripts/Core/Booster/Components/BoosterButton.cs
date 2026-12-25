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

    [Header("Texts")]
    [SerializeField] private string unlockLevelFormat = "Lv.{0}";
    [SerializeField] private string lockedToast = "Unlocks at level {0}";

    private int unlockLevel;

    public bool IsLocked { get; private set; }

    public void Init(BoosterCatalogSO catalog, int level)
    {
        BoosterEntry entry = catalog.Find(id);
        if (entry == null) return;

        unlockLevel = entry.unlockLevel;
        IsLocked = level < unlockLevel;

        unlocked.SetActive(!IsLocked);
        locked.SetActive(IsLocked);
        txtUnlockLevel.text = string.Format(unlockLevelFormat, unlockLevel);

        button.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        if (IsLocked) ToastManager.Instance.ShowToast(string.Format(lockedToast, unlockLevel));
    }
}
