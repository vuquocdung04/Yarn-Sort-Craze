using System;
using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class SpoolLock : MonoBehaviour
    {
        [SerializeField] private Transform shackle;
        [SerializeField] private Transform shackleOpen;
        [SerializeField] private Transform keySlot;

        private GamePlayConfigSO config;

        public Transform KeySlot => keySlot;

        public void Init(GamePlayConfigSO gamePlayConfig)
        {
            config = gamePlayConfig;
        }

        public void Shake()
        {
            transform.DOKill(true);
            transform.DOPunchRotation(new Vector3(0f, 0f, config.lockShakeAngle), config.lockShakeDuration, 8, 0.5f).SetLink(gameObject);
        }

        public void Hit()
        {
            transform.DOKill(true);
            transform.DOPunchScale(transform.localScale * config.lockHitPunch, config.keyTurnDuration, 1, 0f).SetLink(gameObject);
        }

        public void Open(Action onOpened)
        {
            transform.DOKill(true);

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(shackle.DOLocalMove(shackleOpen.localPosition, config.unlockDuration * 0.6f).SetEase(Ease.InOutSine))
                .Join(shackle.DOLocalRotateQuaternion(shackleOpen.localRotation, config.unlockDuration).SetEase(Ease.InOutSine))
                .AppendCallback(() =>
                {
                    onOpened();
                    BreakOff();
                });
        }

        private void BreakOff()
        {
            transform.SetParent(transform.parent.parent, true);
            Vector3 landing = transform.position + config.lockBreakOffset;

            DOTween.Sequence().SetLink(gameObject)
                .Append(transform.DOJump(landing, config.lockBreakHeight, 1, config.lockBreakDuration).SetEase(Ease.Linear))
                .Join(transform.DORotate(new Vector3(0f, 0f, config.lockBreakAngle), config.lockBreakDuration, RotateMode.WorldAxisAdd).SetEase(Ease.OutQuad))
                .Insert(config.lockBreakDuration * 0.55f, transform.DOScale(0f, config.lockBreakDuration * 0.45f).SetEase(Ease.InQuad))
                .OnComplete(() => gameObject.SetActive(false));
        }
    }
}
