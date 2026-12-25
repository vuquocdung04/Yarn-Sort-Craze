using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class StreakFlame : MonoBehaviour
    {
        [Serializable]
        private struct Tier
        {
            public Sprite flame;
            public Color glow;
            public Color spark;
        }

        [SerializeField] private Image image;
        [SerializeField] private TMP_Text txtStep;
        [SerializeField] private ParticleSystem glow;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private Tier[] tiers;
        [SerializeField] private float punch = 0.25f;
        [SerializeField] private float punchDuration = 0.3f;

        private int current = -1;

        public void SetStep(int step, int tierIndex)
        {
            txtStep.SetText("{0}", step);

            tierIndex = Mathf.Min(tierIndex, tiers.Length - 1);
            if (tierIndex == current) return;

            current = tierIndex;
            Tier tier = tiers[current];
            image.sprite = tier.flame;
            Tint(glow, tier.glow);
            Tint(sparks, tier.spark);
        }

        public void Raise(int step, int tierIndex)
        {
            SetStep(step, tierIndex);
            transform.DOKill(true);
            transform.DOPunchScale(Vector3.one * punch, punchDuration, 1, 0f).SetLink(gameObject);
        }

        private static void Tint(ParticleSystem system, Color color)
        {
            ParticleSystem.MainModule main = system.main;
            main.startColor = color;
            if (!system.isPlaying) return;

            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            system.Play();
        }
    }
}
