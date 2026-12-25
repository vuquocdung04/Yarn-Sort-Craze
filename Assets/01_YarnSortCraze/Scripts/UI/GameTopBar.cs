using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class GameTopBar : MonoBehaviour
    {
        [SerializeField] private TMP_Text txtLevel;
        [SerializeField] private TMP_Text txtScore;
        [SerializeField] private string levelFormat = "Level {0}";

        [Header("Progress")]
        [SerializeField] private Image progressFill;
        [SerializeField] private float progressMinWidth = 60f;
        [SerializeField] private float progressMaxWidth = 426f;
        [SerializeField] private Sprite fillNormal;
        [SerializeField] private Sprite fillHard;
        [SerializeField] private Sprite fillSuperHard;

        public void Init(LevelDifficulty difficulty)
        {
            txtLevel.text = string.Format(levelFormat, GameConfigSO.Instance.CurrentLevel);
            progressFill.sprite = GetFill(difficulty);
            SetScore(0);
            SetProgress(0f);
        }

        public void SetScore(int score) => txtScore.SetText("{0}", score);

        public void SetProgress(float progress)
        {
            progressFill.gameObject.SetActive(progress > 0f);

            Vector2 size = progressFill.rectTransform.sizeDelta;
            size.x = Mathf.Lerp(progressMinWidth, progressMaxWidth, progress);
            progressFill.rectTransform.sizeDelta = size;
        }

        private Sprite GetFill(LevelDifficulty difficulty) => difficulty switch
        {
            LevelDifficulty.Hard => fillHard,
            LevelDifficulty.SuperHard => fillSuperHard,
            _ => fillNormal,
        };
    }
}
