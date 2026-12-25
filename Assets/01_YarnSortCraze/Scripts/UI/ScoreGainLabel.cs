using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace YarnSortCraze
{
    public class ScoreGainLabel : MonoBehaviour
    {
        [SerializeField] private TMP_Text txtGain;

        public void Init(int amount, Color top, Color bottom)
        {
            txtGain.SetText("+{0}", amount);
            txtGain.colorGradient = new VertexGradient(top, top, bottom, bottom);
            transform.localScale = Vector3.one * 0.4f;
        }

        public void Fly(Transform target, GamePlayConfigSO config, Action onArrived)
        {
            float drift = ((RectTransform)transform).rect.height * 0.35f * transform.lossyScale.y / transform.localScale.y;

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(transform.DOScale(1f, config.scoreGather).SetEase(Ease.OutBack))
                .AppendInterval(config.scoreHold)
                .Append(transform.DOMove(transform.position + transform.up * drift, config.scoreDrift).SetEase(Ease.OutQuad))
                .Append(transform.DOMove(target.position, config.scoreFlight).SetEase(Ease.InQuad))
                .Join(transform.DOScale(config.scoreFlightScale, config.scoreFlight).SetEase(Ease.InQuad))
                .OnComplete(() => onArrived());
        }
    }
}
