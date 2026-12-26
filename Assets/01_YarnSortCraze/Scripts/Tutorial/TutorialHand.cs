using DG.Tweening;
using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class TutorialHand : MonoBehaviour
    {
        [SerializeField] private SkeletonGraphic hand;
        [SpineAnimation(dataField: "hand")] [SerializeField] private string tapAnimation = "tap";
        [SerializeField] private float showDuration = 0.3f;
        [SerializeField] private float hideDuration = 0.15f;

        [Header("Ring")]
        [SerializeField] private Image ring;
        [SerializeField] private float ringAlpha = 0.8f;
        [SerializeField] private float ringStartScale = 0.25f;
        [SerializeField] private float ringDuration = 0.5f;

        public void Init(Vector3 position, float angle = 0f)
        {
            transform.position = position;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = Vector3.zero;
            transform.DOScale(1f, showDuration).SetEase(Ease.OutBack).SetLink(gameObject);

            SetRing(1f);
            hand.AnimationState.SetAnimation(0, tapAnimation, true);
            hand.AnimationState.Event += OnTouch;
        }

        public void Leave()
        {
            hand.AnimationState.Event -= OnTouch;
            transform.DOKill();
            transform.DOScale(0f, hideDuration).SetEase(Ease.InBack).SetLink(gameObject).OnComplete(Hide);
        }

        private void OnTouch(TrackEntry entry, Spine.Event touch)
        {
            ring.DOKill();
            DOVirtual.Float(0f, 1f, ringDuration, SetRing).SetEase(Ease.OutCubic).SetTarget(ring).SetLink(gameObject);
        }

        private void SetRing(float progress)
        {
            ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(ringStartScale, 1f, progress);

            Color color = ring.color;
            color.a = ringAlpha * (1f - progress);
            ring.color = color;
        }

        private void Hide() => gameObject.SetActive(false);
    }
}
