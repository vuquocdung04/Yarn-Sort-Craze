using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class ShuffleTool : MonoBehaviour
    {
        [SerializeField] private float turns = 2f;
        [SerializeField] private float popDuration = 0.25f;
        [SerializeField] private float leaveDuration = 0.25f;

        public void Init(RectTransform layer, Vector3 worldPoint, float duration)
        {
            transform.SetParent(layer, false);
            transform.position = layer.Project(worldPoint);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.zero;
            transform.DOKill();

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(transform.DOScale(1f, popDuration).SetEase(Ease.OutBack))
                .Insert(0f, transform.DOLocalRotate(new Vector3(0f, 0f, -360f * turns), duration, RotateMode.FastBeyond360).SetEase(Ease.InOutSine))
                .Insert(duration - leaveDuration, transform.DOScale(0f, leaveDuration).SetEase(Ease.InBack))
                .OnComplete(Despawn);
        }

        private void Despawn() => SimplePool2.Despawn(gameObject);
    }
}
