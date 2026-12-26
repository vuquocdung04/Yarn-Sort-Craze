using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class BoosterGift : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private ParticleSystem trail;

    [Header("Split")]
    [SerializeField] private float splitScale = 0.62f;
    [SerializeField] private float splitDuration = 0.35f;
    [SerializeField] private float splitTilt = 25f;
    [SerializeField] private float holdDuration = 0.25f;

    [Header("Fly")]
    [SerializeField] private float flyDuration = 0.6f;

    public void Init(Sprite sprite, Vector3 position)
    {
        icon.sprite = sprite;
        transform.position = position;
    }

    public void Fly(Vector3 scatter, Vector3 bend, RectTransform target, float delay, Action onArrived)
    {
        var rect = (RectTransform)transform;
        float endScale = target.rect.height * target.lossyScale.y / (rect.rect.height * rect.parent.lossyScale.y);
        var tilt = new Vector3(0f, 0f, UnityEngine.Random.Range(-splitTilt, splitTilt));

        DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
            .Append(transform.DOMove(scatter, splitDuration).SetEase(Ease.OutBack))
            .Join(transform.DOScale(splitScale, splitDuration).SetEase(Ease.OutBack))
            .Join(transform.DOLocalRotate(tilt, splitDuration))
            .AppendInterval(holdDuration + delay)
            .AppendCallback(trail.Play)
            .Append(transform.DOPath(new[] { bend, target.position }, flyDuration, PathType.CatmullRom).SetEase(Ease.InQuad))
            .Join(transform.DOScale(endScale, flyDuration).SetEase(Ease.InQuad))
            .Join(transform.DOLocalRotate(Vector3.zero, flyDuration))
            .OnComplete(() => Arrive(onArrived));
    }

    private void Arrive(Action onArrived)
    {
        icon.enabled = false;
        trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        Destroy(gameObject, trail.main.startLifetime.constantMax);
        onArrived();
    }
}
