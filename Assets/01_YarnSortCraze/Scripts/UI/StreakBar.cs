using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class StreakBar : MonoBehaviour
    {
        [Header("Fill")]
        [SerializeField] private RectTransform track;
        [SerializeField] private RectTransform fillArea;
        [SerializeField] private RectTransform fill;
        [SerializeField] private float fillDuration = 0.4f;

        [Header("Stripes")]
        [SerializeField] private List<Image> stripes;
        [SerializeField] private Sprite stripeReached;
        [SerializeField] private Sprite stripePending;

        [Header("Marks")]
        [SerializeField] private List<TMP_Text> marks;
        [SerializeField] private Material markReached;
        [SerializeField] private Material markPending;
        [SerializeField] private float markPunch = 0.5f;
        [SerializeField] private float markPunchDuration = 0.4f;

        [Header("Flame")]
        [SerializeField] private StreakFlame flame;

        private GamePlayConfigSO config;
        private Tween raise;

        public Transform ReachedMark { get; private set; }

        public void Init(GamePlayConfigSO playConfig)
        {
            config = playConfig;

            Fit(stripes, config.StreakLength - 1);
            for (int i = 0; i < config.StreakLength - 1; i++)
                Place(stripes[i].rectTransform, i + 1f);

            Fit(marks, config.streakEntries.Length);
            for (int i = 0; i < config.streakEntries.Length; i++)
            {
                marks[i].SetText("x{0}", config.streakEntries[i].multiplier);
                Place(marks[i].rectTransform, config.streakEntries[i].step - 0.5f);
            }
        }

        public void SetStep(int step)
        {
            raise?.Kill();

            int reached = config.CountStreakReached(step);
            SetProgress(step);
            SetMarks(reached);
            flame.SetStep(step, reached);
        }

        public void Raise(int step, Action onArrived)
        {
            raise?.Kill();
            raise = DOVirtual.Float(step - 1, step, fillDuration, SetProgress).SetEase(Ease.InOutQuad).SetLink(gameObject)
                .OnComplete(() =>
                {
                    Arrive(step);
                    onArrived();
                });
        }

        private void Arrive(int step)
        {
            int reached = config.CountStreakReached(step);
            SetMarks(reached);
            flame.Raise(step, reached);

            if (ReachedMark == null) return;

            ReachedMark.DOKill(true);
            ReachedMark.DOPunchScale(Vector3.one * markPunch, markPunchDuration, 1, 0f).SetLink(gameObject);
        }

        private void SetProgress(float steps)
        {
            float width = steps > 0f ? Mathf.Lerp(fillArea.rect.height, fillArea.rect.width, steps / config.StreakLength) : 0f;
            fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);

            float end = width - fillArea.rect.width * 0.5f;
            foreach (Image stripe in stripes)
                stripe.sprite = stripe.rectTransform.anchoredPosition.x < end ? stripeReached : stripePending;
        }

        private void SetMarks(int reached)
        {
            for (int i = 0; i < marks.Count; i++)
                marks[i].fontSharedMaterial = i < reached ? markReached : markPending;

            ReachedMark = reached > 0 ? marks[reached - 1].transform : null;
        }

        private void Place(RectTransform item, float steps)
        {
            float x = (steps / config.StreakLength - 0.5f) * track.rect.width;
            item.anchoredPosition = new Vector2(x, item.anchoredPosition.y);
        }

        private static void Fit<T>(List<T> items, int count) where T : Component
        {
            while (items.Count < count) items.Add(Instantiate(items[0], items[0].transform.parent));
            for (int i = 0; i < items.Count; i++) items[i].gameObject.SetActive(i < count);
        }
    }
}
