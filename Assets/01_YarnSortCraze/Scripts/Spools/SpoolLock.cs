using System;
using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class SpoolLock : QueueItem
    {
        [SerializeField] private Transform shackle;
        [SerializeField] private Transform shackleOpen;
        [SerializeField] private Transform keySlot;

        private GamePlayConfigSO config;
        private Vector3 baseScale;
        private bool opening;

        public override bool IsBlocked => true;
        public Transform KeySlot => keySlot;
        public bool NeedsKey { get; private set; }
        protected override Vector3 QueueOffset => config.lockOffset;

        public void Init(GamePlayConfigSO gamePlayConfig)
        {
            config = gamePlayConfig;
            baseScale = transform.localScale;
            NeedsKey = true;

            var body = GetComponentInChildren<Renderer>();
            body.sharedMaterials = new[] { body.sharedMaterial, config.lockShadow };
        }

        public void ClaimKey() => NeedsKey = false;

        protected override void PlayReject()
        {
            if (opening) return;

            this.DOKill(true);
            transform.DOPunchRotation(new Vector3(0f, 0f, config.lockShakeAngle), config.lockShakeDuration, 8, 0.5f).SetTarget(this).SetLink(gameObject);
        }

        public void Hit()
        {
            AudioManager.Sfx(AudioKeys.LOCK_OPEN);
            this.DOKill(true);
            transform.DOPunchScale(baseScale * config.lockHitPunch, config.keyTurnDuration, 1, 0f).SetTarget(this).SetLink(gameObject);
        }

        public void Open(Action onGone)
        {
            opening = true;
            this.DOKill(true);

            DOTween.Sequence().SetTarget(this).SetLink(gameObject)
                .Append(shackle.DOLocalMove(shackleOpen.localPosition, config.unlockDuration * 0.6f).SetEase(Ease.InOutSine))
                .Join(shackle.DOLocalRotateQuaternion(shackleOpen.localRotation, config.unlockDuration).SetEase(Ease.InOutSine))
                .Append(transform.DOScale(baseScale * config.lockPopScale, config.lockPopDuration).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(0f, config.lockVanishDuration).SetEase(Ease.InQuad))
                .OnComplete(() =>
                {
                    gameObject.SetActive(false);
                    onGone();
                });
        }
    }
}
