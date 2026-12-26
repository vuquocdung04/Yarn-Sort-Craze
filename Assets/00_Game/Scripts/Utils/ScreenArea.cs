using System;
using UnityEngine;

namespace Core.GameUI.Util
{
    public class ScreenArea : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [Tooltip("Tính phần trăm trong vùng an toàn, né tai thỏ và thanh vuốt đáy.")]
        [SerializeField] private bool useSafeArea = true;
        [SerializeField, Range(0f, 1f)] private float widthPercent = 0.9f;
        [SerializeField, Range(0f, 1f)] private float bottomPercent = 0f;
        [SerializeField, Range(0f, 1f)] private float topPercent = 1f;

        [Header("Gizmos")]
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private Color gizmoColor = new(1f, 0.55f, 0.1f);
        [SerializeField, Range(0f, 0.5f)] private float gizmoFillAlpha = 0.12f;

        private static readonly Rect FullView = new(0f, 0f, 1f, 1f);

        private Vector2Int lastScreenSize;
        private Rect lastSafeArea;
        private bool started;

        public event Action Changed;

        public static Rect SafeViewport
        {
            get
            {
                if (Screen.width <= 0 || Screen.height <= 0) return FullView;

                Rect safe = Screen.safeArea;
                Rect view = Rect.MinMaxRect(
                    Mathf.Clamp01(safe.xMin / Screen.width),
                    Mathf.Clamp01(safe.yMin / Screen.height),
                    Mathf.Clamp01(safe.xMax / Screen.width),
                    Mathf.Clamp01(safe.yMax / Screen.height));

                return view.width > 0f && view.height > 0f ? view : FullView;
            }
        }

        public void Init()
        {
            started = true;
            CaptureScreen();
        }

        public Rect ViewportRect() => ViewportRect(SafeViewport);

        public Rect ViewportRect(Rect safeViewport)
        {
            Rect view = useSafeArea ? safeViewport : FullView;
            float min = Mathf.Min(bottomPercent, topPercent);
            float max = Mathf.Max(bottomPercent, topPercent);
            float width = view.width * widthPercent;

            return Rect.MinMaxRect(
                view.center.x - width * 0.5f,
                view.yMin + view.height * min,
                view.center.x + width * 0.5f,
                view.yMin + view.height * max);
        }

        public bool TryGetPlane(out Matrix4x4 plane, out Vector2 size)
        {
            plane = Matrix4x4.identity;
            size = Vector2.zero;
            if (targetCamera == null) return false;

            Transform view = targetCamera.transform;
            float distance = Vector3.Dot(transform.position - view.position, view.forward);
            plane = Matrix4x4.TRS(view.position + view.forward * distance, view.rotation, Vector3.one);

            Vector3 min = plane.inverse.MultiplyPoint3x4(targetCamera.ViewportToWorldPoint(new Vector3(0f, 0f, distance)));
            Vector3 max = plane.inverse.MultiplyPoint3x4(targetCamera.ViewportToWorldPoint(new Vector3(1f, 1f, distance)));
            size = new Vector2(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y));
            return size.x > 0f && size.y > 0f;
        }

        private void Update()
        {
            if (!started) return;
            if (Screen.width == lastScreenSize.x && Screen.height == lastScreenSize.y && Screen.safeArea == lastSafeArea) return;

            CaptureScreen();
            Changed?.Invoke();
        }

        private void OnValidate()
        {
            if (started) Changed?.Invoke();
        }

        private void CaptureScreen()
        {
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastSafeArea = Screen.safeArea;
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos || !TryGetPlane(out Matrix4x4 plane, out Vector2 size)) return;

            Gizmos.matrix = plane;
            Color fill = gizmoColor;
            fill.a = gizmoFillAlpha;
            DrawRect(ViewportRect(), size, gizmoColor, fill);
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos || !TryGetPlane(out Matrix4x4 plane, out Vector2 size)) return;

            Gizmos.matrix = plane;
            DrawRect(FullView, size, new Color(1f, 1f, 1f, 0.4f), Color.clear);
            if (useSafeArea) DrawRect(SafeViewport, size, new Color(1f, 0.92f, 0.2f, 0.9f), Color.clear);
        }

        private static void DrawRect(Rect view, Vector2 planeSize, Color line, Color fill)
        {
            Vector3 center = (view.center - Vector2.one * 0.5f) * planeSize;
            Vector3 size = view.size * planeSize;

            if (fill.a > 0f)
            {
                Gizmos.color = fill;
                Gizmos.DrawCube(center, size);
            }

            Gizmos.color = line;
            Gizmos.DrawWireCube(center, size);
        }
    }
}