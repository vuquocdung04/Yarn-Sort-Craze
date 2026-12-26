using DG.Tweening;
using Spine;
using Spine.Unity;
using TMPro;
using UnityEngine;

namespace YarnSortCraze
{
    public class TutorialTip : MonoBehaviour
    {
        private const int BODY_TRACK = 0;
        private const int MOUTH_TRACK = 1;

        [Header("Cat")]
        [SerializeField] private SkeletonGraphic cat;
        [SpineAnimation(dataField: "cat")] [SerializeField] private string appearAnimation = "appear";
        [SpineAnimation(dataField: "cat")] [SerializeField] private string idleAnimation = "tip_idle_B";
        [SpineAnimation(dataField: "cat")] [SerializeField] private string talkAnimation = "say_text";
        [SpineAnimation(dataField: "cat")] [SerializeField] private string leaveAnimation = "out";

        [Header("Box")]
        [SerializeField] private RectTransform box;
        [SerializeField] private TMP_Text txtTip;
        [SerializeField] private float boxDelay = 0.25f;
        [SerializeField] private float boxDuration = 0.3f;
        [SerializeField] private float hideDuration = 0.2f;
        [SerializeField] private float charactersPerSecond = 28f;

        private bool leaving;

        public void Init(string tipKey, float height)
        {
            ((RectTransform)transform).anchoredPosition += Vector2.up * height;
            LocalizedTMP.Bind(txtTip).SetKey(tipKey);
            txtTip.maxVisibleCharacters = 0;

            cat.AnimationState.SetAnimation(BODY_TRACK, appearAnimation, false);
            cat.AnimationState.AddAnimation(BODY_TRACK, idleAnimation, true, 0f);

            box.localScale = Vector3.zero;
            box.DOScale(1f, boxDuration).SetDelay(boxDelay).SetEase(Ease.OutBack).SetLink(gameObject).OnComplete(Talk);
        }

        public void Leave()
        {
            if (leaving) return;

            leaving = true;
            txtTip.DOKill();
            box.DOKill();
            box.DOScale(0f, hideDuration).SetEase(Ease.InBack).SetLink(gameObject).OnComplete(Hide);

            StopTalking();
            TrackEntry entry = cat.AnimationState.SetAnimation(BODY_TRACK, leaveAnimation, false);
            entry.MixDuration = 0f;
        }

        private void Talk()
        {
            txtTip.ForceMeshUpdate();
            int count = txtTip.textInfo.characterCount;
            cat.AnimationState.SetAnimation(MOUTH_TRACK, talkAnimation, true);

            DOTween.To(() => txtTip.maxVisibleCharacters, ShowCharacters, count, count / charactersPerSecond)
                .SetEase(Ease.Linear).SetTarget(txtTip).SetLink(gameObject).OnComplete(FinishTalking);
        }

        private void ShowCharacters(int count) => txtTip.maxVisibleCharacters = count;

        private void FinishTalking()
        {
            txtTip.maxVisibleCharacters = int.MaxValue;
            StopTalking();
        }

        private void StopTalking() => cat.AnimationState.SetEmptyAnimation(MOUTH_TRACK, 0.1f);

        private void Hide() => gameObject.SetActive(false);
    }
}
