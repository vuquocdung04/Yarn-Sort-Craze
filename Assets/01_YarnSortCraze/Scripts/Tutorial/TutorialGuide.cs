using System.Collections.Generic;
using UnityEngine;

namespace YarnSortCraze
{
    public class TutorialGuide : MonoBehaviour
    {
        [SerializeField] private RectTransform handLayer;
        [SerializeField] private TutorialHand handPrefab;
        [SerializeField] private TutorialTip tip;

        private readonly Dictionary<Spool, TutorialHand> hands = new();

        public bool IsDone => hands.Count == 0;

        public void Init(TutorialEntry entry, SpoolQueue queue, float tipHeight)
        {
            foreach (int column in entry.columns)
            {
                Spool spool = queue.GetFront(column);
                if (spool == null || hands.ContainsKey(spool)) continue;

                TutorialHand hand = Instantiate(handPrefab, handLayer);
                hand.Init(handLayer.Project(spool.Core.position));
                hands.Add(spool, hand);
            }

            tip.Init(entry.tipKey, tipHeight);
        }

        public bool IsTarget(Spool spool) => hands.ContainsKey(spool);

        public void OnTaken(Spool spool)
        {
            if (hands.Remove(spool, out TutorialHand hand)) hand.Leave();
            if (IsDone) tip.Leave();
        }
    }
}
