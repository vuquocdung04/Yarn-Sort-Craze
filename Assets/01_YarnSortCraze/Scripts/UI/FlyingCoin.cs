using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class FlyingCoin : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float turnsPerFlight = 2f;

        public void Init(int startFrame)
        {
            image.sprite = frames[startFrame % frames.Length];
            transform.localScale = Vector3.zero;
        }

        public void Fly(Vector3 scatter, Vector3 bend, Vector3 target, float delay, float duration, Action onArrived)
        {
            float scatterDuration = duration * 0.35f;

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject).SetDelay(delay)
                .Append(transform.DOMove(scatter, scatterDuration).SetEase(Ease.OutQuad))
                .Join(transform.DOScale(1f, scatterDuration).SetEase(Ease.OutBack))
                .Append(transform.DOPath(new[] { bend, target }, duration, PathType.CatmullRom).SetEase(Ease.InQuad))
                .Join(transform.DOScale(0.8f, duration).SetEase(Ease.InQuad))
                .Insert(0f, DOVirtual.Float(0f, frames.Length * turnsPerFlight, duration + scatterDuration, SetFrame).SetEase(Ease.Linear))
                .OnComplete(() => onArrived());
        }

        private void SetFrame(float value) => image.sprite = frames[(int)value % frames.Length];
    }
}
