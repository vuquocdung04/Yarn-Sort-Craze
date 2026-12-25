using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class FireworkRocket : MonoBehaviour
    {
        [SerializeField] private TrailRenderer trail;
        [SerializeField] private SpriteRenderer head;
        [SerializeField] private float trailWidth = 9f;

        public void Init(float unitsPerPixel)
        {
            transform.localScale = Vector3.one * unitsPerPixel;
            trail.widthMultiplier = trailWidth * unitsPerPixel;
            trail.Clear();
            trail.emitting = true;
            head.enabled = true;
        }

        public Tween Fly(Vector3 bend, Vector3 apex, float duration)
        {
            return transform.DOPath(new[] { bend, apex }, duration, PathType.CatmullRom).SetEase(Ease.OutQuad);
        }

        public void Stop()
        {
            trail.emitting = false;
            head.enabled = false;
        }
    }
}
