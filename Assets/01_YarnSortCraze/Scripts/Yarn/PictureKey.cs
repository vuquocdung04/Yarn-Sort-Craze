using System;
using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class PictureKey : MonoBehaviour
    {
        private const float ALIGN_START = 0.55f;
        private const float INSERT_DEPTH = 0.6f;

        [SerializeField] private Transform model;
        [SerializeField] private GameObject halo;

        private GamePlayConfigSO config;

        public void Init(GamePlayConfigSO gamePlayConfig, float tilt)
        {
            config = gamePlayConfig;
            model.localRotation = Roll(tilt - config.keySwayAngle);
            model.DOLocalRotateQuaternion(Roll(tilt + config.keySwayAngle), config.keySwayDuration)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        }

        public void Place(Vector3 position, Quaternion rotation, float length)
        {
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = Vector3.one * length;
        }

        public void FallTo(Transform slot, Action onInserted, Action onTurned)
        {
            model.DOKill();
            halo.SetActive(false);

            Vector3 position = transform.position;
            Quaternion rotation = transform.rotation;
            float length = transform.localScale.x * config.keyPopScale;

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(transform.DOScale(length, config.keyPopDuration).SetEase(Ease.OutBack))
                .Join(model.DOLocalRotateQuaternion(Quaternion.identity, config.keyPopDuration).SetEase(Ease.OutQuad))
                .Append(DOVirtual.Float(0f, 1f, config.keyFallDuration, t => Fall(position, rotation, length, slot, t)).SetEase(Ease.InQuad))
                .AppendCallback(() => transform.SetParent(slot, true))
                .Append(transform.DOLocalMove(Vector3.zero, config.keyInsertDuration).SetEase(Ease.InQuad))
                .AppendCallback(() => onInserted())
                .Append(transform.DOLocalRotate(new Vector3(0f, 90f, 0f), config.keyTurnDuration).SetEase(Ease.InOutSine))
                .AppendCallback(() => onTurned());
        }

        private void Fall(Vector3 from, Quaternion fromRotation, float fromLength, Transform slot, float progress)
        {
            Vector3 to = slot.position + slot.up * INSERT_DEPTH;
            Vector3 top = Vector3.Lerp(from, to, 0.3f) + fromRotation * Vector3.up * config.keyFallArc;
            Vector3 position = Vector3.Lerp(Vector3.Lerp(from, top, progress), Vector3.Lerp(top, to, progress), progress);
            Quaternion spin = fromRotation * Roll(-360f * progress);
            float align = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ALIGN_START, 1f, progress));

            transform.SetPositionAndRotation(position, Quaternion.Slerp(spin, slot.rotation, align));
            transform.localScale = Vector3.one * Mathf.Lerp(fromLength, slot.lossyScale.x, progress);
        }

        private static Quaternion Roll(float angle) => Quaternion.Euler(0f, 0f, angle);
    }
}
