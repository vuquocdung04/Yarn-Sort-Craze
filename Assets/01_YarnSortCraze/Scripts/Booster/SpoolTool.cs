using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public abstract class SpoolTool : MonoBehaviour
    {
        [SerializeField] private Vector2 offset;
        [SerializeField] private bool leansToSpool;
        [SerializeField] private float popDuration = 0.25f;
        [SerializeField] private float leaveDuration = 0.2f;

        private Spool spool;
        private RectTransform layer;
        private float side;

        public void Init(Spool target, RectTransform parent)
        {
            spool = target;
            layer = parent;
            side = target.transform.position.x > 0.1f ? -1f : 1f;

            transform.SetParent(parent, false);
            transform.localRotation = Quaternion.identity;
            Follow();
            Setup(target);

            transform.DOKill();
            transform.localScale = Vector3.zero;
            transform.DOScale(new Vector3(leansToSpool ? -side : 1f, 1f, 1f), popDuration).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        protected abstract void Setup(Spool target);

        protected abstract void Tick(float deltaTime);

        private void Update()
        {
            if (spool == null) return;

            Tick(Time.deltaTime);

            if (spool.IsFilling) Follow();
            else Leave();
        }

        private void Follow() => transform.localPosition = layer.InverseTransformPoint(layer.Project(spool.Core.position)) + new Vector3(offset.x * side, offset.y, 0f);

        private void Leave()
        {
            spool = null;
            transform.DOKill();
            transform.DOScale(0f, leaveDuration).SetEase(Ease.InBack).SetLink(gameObject).OnComplete(Despawn);
        }

        private void Despawn() => SimplePool2.Despawn(gameObject);
    }
}
