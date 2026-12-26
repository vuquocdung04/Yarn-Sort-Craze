using UnityEngine;

namespace YarnSortCraze
{
    public class BoosterGuide : MonoBehaviour
    {
        [SerializeField] private UIFocusHole focus;
        [SerializeField] private RectTransform handLayer;
        [SerializeField] private TutorialHand handPrefab;
        [Tooltip("Góc xoay bàn tay khi chỉ vào nút, để tay chỉ từ trên xuống và không bị mép dưới màn hình cắt.")]
        [SerializeField] private float buttonHandAngle = 90f;

        private BoosterController boosters;
        private BoosterButton waiting;
        private TutorialHand hand;

        public void Init(BoosterController boosterController)
        {
            boosters = boosterController;
            focus.Init();
        }

        public async Awaitable PlayAsync(BoosterButton button)
        {
            if (!boosters.CanUse(button)) return;

            waiting = button;
            boosters.CanCancel = false;
            focus.Focus((RectTransform)button.transform, () => Point(button.Icon.position, buttonHandAngle));
            await AwaitableEx.WaitUntil(() => waiting == null, destroyCancellationToken);

            if (boosters.TryFindExample(out Spool spool)) Point(spool.Core.position, 0f);
            await AwaitableEx.WaitUntil(() => !boosters.IsBusy, destroyCancellationToken);

            HideHand();
            boosters.CanCancel = true;
        }

        public bool TryPress(BoosterButton button)
        {
            if (waiting != button) return false;

            waiting = null;
            HideHand();
            focus.Release();
            return true;
        }

        private void Point(Vector3 position, float angle)
        {
            hand = Instantiate(handPrefab, handLayer);
            hand.Init(handLayer.Project(position), angle);
        }

        private void HideHand()
        {
            if (hand != null) hand.Leave();
            hand = null;
        }
    }
}
