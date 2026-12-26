using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class SpoolBox : SpoolCover
    {
        [SerializeField] private Transform lid;
        [SerializeField] private Transform fxPoint;

        private Quaternion lidClosed;
        private float lidAngle;

        protected override void Setup()
        {
            lidClosed = lid.localRotation;
        }

        protected override Sequence PlayCount(float progress)
        {
            float rise = Config.boxHopDuration * 0.35f;
            Vector3 punch = Vector3.Scale(BaseScale, new Vector3(1f, -1f, 1f)) * Config.boxHopPunch;

            return DOTween.Sequence()
                .Append(DOVirtual.Float(lidAngle, Config.boxHopAngle, rise, SetLid).SetEase(Ease.OutQuad))
                .Append(DOVirtual.Float(Config.boxHopAngle, 0f, Config.boxHopDuration - rise, SetLid).SetEase(Ease.OutBounce))
                .Insert(0f, transform.DOPunchScale(punch, Config.boxHopDuration, 1, 0f));
        }

        protected override Sequence PlayOpen()
        {
            Vector3 squash = Vector3.Scale(BaseScale, new Vector3(1.1f, 0.85f, 1.1f));

            return DOTween.Sequence()
                .Append(transform.DOScale(squash, Config.boxOpenDelay).SetEase(Ease.OutQuad))
                .Join(DOVirtual.Float(lidAngle, 0f, Config.boxOpenDelay, SetLid))
                .AppendCallback(PlayFx)
                .Append(DOVirtual.Float(0f, Config.boxOpenAngle, Config.boxOpenDuration, SetLid).SetEase(Ease.OutBack))
                .Join(transform.DOScale(BaseScale, Config.boxOpenDuration).SetEase(Ease.OutBack))
                .InsertCallback(Config.boxOpenDelay + Config.boxOpenDuration * 0.6f, NotifyOpened)
                .AppendInterval(Config.boxLinger)
                .Append(transform.DOScale(0f, Config.boxLeaveDuration).SetEase(Ease.InBack));
        }

        private void PlayFx()
        {
            AudioManager.Sfx(AudioKeys.BOX_OPEN);
            SimplePool2.Spawn(Config.boxOpenFx, fxPoint.position, fxPoint.rotation).PlayPooled();
        }

        private void SetLid(float angle)
        {
            lidAngle = angle;
            lid.localRotation = Quaternion.AngleAxis(angle, Vector3.right) * lidClosed;
        }
    }
}
