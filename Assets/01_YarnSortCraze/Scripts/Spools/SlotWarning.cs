using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class SlotWarning : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer icon;

        private GamePlayConfigSO config;
        private Vector3 baseScale;

        public int Slot { get; private set; } = -1;

        public void Init(GamePlayConfigSO gamePlayConfig)
        {
            config = gamePlayConfig;
            baseScale = transform.localScale;
            gameObject.SetActive(false);
        }

        public void Show(int slot, Vector3 position)
        {
            if (Slot == slot) return;

            Slot = slot;
            this.DOKill();
            gameObject.SetActive(true);
            transform.position = position;
            transform.localScale = baseScale * 0.8f;
            SetAlpha(0f);

            DOTween.Sequence().SetTarget(this).SetLink(gameObject)
                .Append(icon.DOFade(1f, config.warningFadeDuration))
                .Join(transform.DOScale(baseScale, config.warningFadeDuration).SetEase(Ease.OutBack))
                .OnComplete(Pulse);
        }

        public void Hide()
        {
            if (Slot < 0) return;

            Slot = -1;
            this.DOKill();
            icon.DOFade(0f, config.warningFadeDuration).SetTarget(this).SetLink(gameObject).OnComplete(Disable);
        }

        private void Pulse()
        {
            icon.DOFade(config.warningMinAlpha, config.warningPulseDuration)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetTarget(this).SetLink(gameObject);
        }

        private void Disable() => gameObject.SetActive(false);

        private void SetAlpha(float alpha)
        {
            Color color = icon.color;
            color.a = alpha;
            icon.color = color;
        }
    }
}
