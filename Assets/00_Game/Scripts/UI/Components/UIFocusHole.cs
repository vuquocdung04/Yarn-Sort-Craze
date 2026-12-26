using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class UIFocusHole : MonoBehaviour, ICanvasRaycastFilter
{
    private static readonly int HoleCenterId = Shader.PropertyToID("_HoleCenter");
    private static readonly int HoleSizeId = Shader.PropertyToID("_HoleSize");
    private static readonly int HoleRadiusId = Shader.PropertyToID("_HoleRadius");

    [SerializeField] private Image image;
    [Tooltip("Lỗ sáng rộng hơn mục tiêu bao nhiêu ở mỗi phía.")]
    [SerializeField] private Vector2 padding = new(24f, 24f);
    [SerializeField] private float cornerRadius = 60f;
    [SerializeField] private float focusDuration = 0.45f;
    [SerializeField] private float releaseDuration = 0.25f;

    private readonly Vector3[] corners = new Vector3[4];
    private RectTransform space;
    private RectTransform target;
    private Material material;
    private Rect hole;
    private float alpha;
    private bool focused;

    public void Init()
    {
        space = (RectTransform)GetComponentInParent<Canvas>(true).transform;
        alpha = image.color.a;
        material = new Material(image.material);
        image.material = material;
        gameObject.SetActive(false);
    }

    public void Focus(RectTransform focusTarget, Action onFocused = null)
    {
        this.DOKill();
        target = focusTarget;
        focused = false;
        image.raycastTarget = true;
        SetAlpha(alpha);
        SetProgress(0f);
        gameObject.SetActive(true);

        DOVirtual.Float(0f, 1f, focusDuration, SetProgress).SetEase(Ease.OutCubic).SetTarget(this).SetLink(gameObject).OnComplete(() =>
        {
            focused = true;
            onFocused?.Invoke();
        });
    }

    public void Release()
    {
        this.DOKill();
        focused = false;
        image.raycastTarget = false;
        DOVirtual.Float(image.color.a, 0f, releaseDuration, SetAlpha).SetTarget(this).SetLink(gameObject).OnComplete(Hide);
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (!focused) return true;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screenPoint, eventCamera, out Vector2 point);
        return !hole.Contains(point);
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }

    private void SetProgress(float progress)
    {
        target.GetWorldCorners(corners);
        Vector2 min = space.InverseTransformPoint(corners[0]);
        Vector2 max = space.InverseTransformPoint(corners[2]);
        Vector2 center = (min + max) * 0.5f;
        Vector2 size = Vector2.LerpUnclamped(Vector2.one * GetOpenSize(center), max - min + padding * 2f, progress);

        hole = new Rect(center - size * 0.5f, size);
        material.SetVector(HoleCenterId, center);
        material.SetVector(HoleSizeId, size);
        material.SetFloat(HoleRadiusId, cornerRadius);
    }

    private float GetOpenSize(Vector2 center)
    {
        Rect screen = space.rect;
        float width = Mathf.Max(center.x - screen.xMin, screen.xMax - center.x);
        float height = Mathf.Max(center.y - screen.yMin, screen.yMax - center.y);
        return 2f * Mathf.Max(width, height) + cornerRadius;
    }

    private void SetAlpha(float value)
    {
        Color color = image.color;
        color.a = value;
        image.color = color;
    }

    private void Hide() => gameObject.SetActive(false);
}
