using UnityEngine;
using UnityEngine.UI;

public class SettingGameBox : SettingBaseBox
{
    public Button btnRestart;
    public Button btnHome;
    public Button btnCheat;

    [Header("Language")]
    [SerializeField] private Button btnLanguage;

    [SerializeField] private GameObject musicTrackRow;

    protected override void OnInit()
    {
        btnRestart.onClick.AddListener(Restart);

        if (btnHome != null)
            btnHome.onClick.AddListener(() => ShowQuit(QuitAction.Leave));

        if (btnCheat != null)
            btnCheat.onClick.AddListener(() => PopupManager.Show<CheatBox>().Forget());

        if (btnLanguage != null)
            btnLanguage.onClick.AddListener(ShowLanguage);

        if (musicTrackRow != null) musicTrackRow.SetActive(false);
    }

    private static void Restart() => SceneTransitionManager.Instance.ReloadScene();

    private static void ShowQuit(QuitAction action) =>
        PopupManager.Show<QuitLevelBox>(box => box.Setup(action), cover: true).Forget();

    private static void ShowLanguage() => PopupManager.Show<LanguageBox>(cover: true).Forget();
}
