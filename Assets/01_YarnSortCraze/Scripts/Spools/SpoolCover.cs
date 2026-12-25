using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace YarnSortCraze
{
    public abstract class SpoolCover : MonoBehaviour
    {
        [SerializeField] private TextMeshPro label;
        [SerializeField] private bool hidesSpool;

        private Action onOpened;
        private int total;

        public bool HidesSpool => hidesSpool;
        public bool IsOpened { get; private set; }
        protected GamePlayConfigSO Config { get; private set; }
        protected Vector3 BaseScale { get; private set; }

        public void Init(int count, GamePlayConfigSO gamePlayConfig)
        {
            Config = gamePlayConfig;
            BaseScale = transform.localScale;
            total = count;
            label.SetText("{0}", count);
            Setup();
        }

        public void CountDown(int left)
        {
            Settle();
            label.SetText("{0}", left);
            label.transform.DOPunchScale(Vector3.one * Config.coverNumberPunch, Config.coverNumberDuration, 1, 0f).SetTarget(this).SetLink(gameObject);
            PlayCount(1f - (float)left / total).SetTarget(this).SetLink(gameObject);
        }

        public void Open(Action opened)
        {
            Settle();
            onOpened = opened;
            label.gameObject.SetActive(false);
            PlayOpen().SetTarget(this).SetLink(gameObject).OnComplete(() => gameObject.SetActive(false));
        }

        public void Release()
        {
            NotifyOpened();
            transform.SetParent(transform.parent.parent, true);
        }

        public void Shake()
        {
            transform.DOKill(true);
            transform.DOPunchRotation(new Vector3(0f, 0f, Config.coverShakeAngle), Config.coverShakeDuration, 8, 0.5f).SetLink(gameObject);
        }

        protected abstract void Setup();

        protected abstract Sequence PlayCount(float progress);

        protected abstract Sequence PlayOpen();

        protected void NotifyOpened()
        {
            if (IsOpened) return;

            IsOpened = true;
            onOpened();
        }

        private void Settle()
        {
            this.DOKill();
            transform.localScale = BaseScale;
            label.transform.localScale = Vector3.one;
        }
    }
}
