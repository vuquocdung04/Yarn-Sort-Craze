using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class GameThemeView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Image backgroundShade;
        [SerializeField] private SpriteRenderer[] slots;
        [SerializeField] private Image bottomBar;
        [SerializeField] private Image[] boosterFrames;
        [SerializeField] private Image settingButton;

        public void Init(ThemeEntry theme)
        {
            if (theme == null) return;

            background.sprite = theme.background;
            backgroundShade.sprite = theme.backgroundShade;
            bottomBar.sprite = theme.bottomBar;
            settingButton.sprite = theme.roundButton;

            foreach (SpriteRenderer slot in slots) slot.sprite = theme.slot;
            foreach (Image frame in boosterFrames) frame.sprite = theme.boosterFrame;
        }
    }
}
