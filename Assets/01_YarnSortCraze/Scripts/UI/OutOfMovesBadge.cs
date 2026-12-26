using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class OutOfMovesBadge : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform badge;
        [SerializeField] private float appearScale = 0.4f;
        [SerializeField] private float appearDuration = 0.3f;
        [SerializeField] private float shakeAngle = 4f;
        [SerializeField] private float shakeDuration = 0.4f;
        [SerializeField] private float hideDuration = 0.2f;

        private float holdDuration;

        public void Init(GamePlayConfigSO config)
        {
            holdDuration = config.outOfMovesHold;
            gameObject.SetActive(false);
        }

        public async Awaitable PlayAsync()
        {
            gameObject.SetActive(true);
            AudioManager.Sfx(AudioKeys.SPOOL_BLOCKED);
            await Appear().ToAwaitable(destroyCancellationToken);
            Hide();
        }

        private Sequence Appear()
        {
            group.alpha = 0f;
            badge.localScale = Vector3.one * appearScale;
            badge.localRotation = Quaternion.identity;

            return DOTween.Sequence().SetLink(gameObject)
                .Append(group.DOFade(1f, appearDuration * 0.5f))
                .Join(badge.DOScale(1f, appearDuration).SetEase(Ease.OutBack))
                .Insert(appearDuration * 0.5f, badge.DOPunchRotation(new Vector3(0f, 0f, shakeAngle), shakeDuration, 8, 0.5f))
                .AppendInterval(holdDuration);
        }

        private void Hide()
        {
            DOTween.Sequence().SetLink(gameObject)
                .Append(group.DOFade(0f, hideDuration))
                .Join(badge.DOScale(appearScale, hideDuration).SetEase(Ease.InBack))
                .OnComplete(() => gameObject.SetActive(false));
        }
    }
}
