using DG.Tweening;
using RDG;
using UnityEngine;

namespace YarnSortCraze
{
    public abstract class QueueItem : MonoBehaviour
    {
        private const long REJECT_VIBRATION = 30;

        public virtual int Size => 1;
        public abstract bool IsBlocked { get; }
        protected virtual Vector3 QueueOffset => Vector3.zero;
        protected Vector3 QueuePosition { get; set; }

        public void Reject()
        {
            AudioManager.Sfx(AudioKeys.SPOOL_BLOCKED);
            Vibration.Vibrate(REJECT_VIBRATION);
            PlayReject();
        }

        public void PlaceInQueue(Vector3 position)
        {
            QueuePosition = position;
            transform.localPosition = position + QueueOffset;
        }

        public void MoveInQueue(Vector3 position, float duration, float delay)
        {
            if (QueuePosition == position) return;

            QueuePosition = position;
            transform.DOKill();
            transform.DOLocalMove(position + QueueOffset, duration).SetDelay(delay).SetEase(Ease.OutQuad).SetLink(gameObject);
        }

        protected abstract void PlayReject();
    }
}
