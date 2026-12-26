using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace Core.GameUI.Util
{
    [CustomEditor(typeof(ScreenArea))]
    [CanEditMultipleObjects]
    public class ScreenAreaEditor : OdinEditor
    {
        private static readonly Color WidthColor = new(0.35f, 0.8f, 1f);
        private static readonly Color MoveColor = new(1f, 1f, 1f, 0.9f);

        private void OnSceneGUI()
        {
            var area = target as ScreenArea;
            if (area != null && area.TryGetPlane(out Matrix4x4 plane, out Vector2 size)) DrawHandles(area, plane, size);
        }

        private static void DrawHandles(ScreenArea area, Matrix4x4 plane, Vector2 size)
        {
            Rect rect = area.ViewportRect();
            var data = new SerializedObject(area);
            data.Update();

            SerializedProperty bottom = data.FindProperty("bottomPercent");
            SerializedProperty top = data.FindProperty("topPercent");
            SerializedProperty width = data.FindProperty("widthPercent");
            Rect view = data.FindProperty("useSafeArea").boolValue ? ScreenArea.SafeViewport : new Rect(0f, 0f, 1f, 1f);
            Color color = data.FindProperty("gizmoColor").colorValue;
            float snap = Event.current.control ? 0.01f : 0.0001f;
            float edgeX = rect.center.x - rect.width * 0.2f;
            float moveX = rect.center.x + rect.width * 0.2f;

            using (new Handles.DrawingScope(plane))
            {
                if (Drag(new Vector2(edgeX, rect.yMax), Vector3.up, size, color, out Vector2 moved))
                    top.floatValue = Mathf.Clamp(ToPercent(moved.y, view, snap), bottom.floatValue, 1f);

                if (Drag(new Vector2(edgeX, rect.yMin), Vector3.up, size, color, out moved))
                    bottom.floatValue = Mathf.Clamp(ToPercent(moved.y, view, snap), 0f, top.floatValue);

                if (Drag(new Vector2(rect.xMax, rect.center.y), Vector3.right, size, WidthColor, out moved))
                    width.floatValue = Mathf.Clamp(Snap((moved.x - view.center.x) * 2f / view.width, snap), 0.05f, 1f);

                if (Drag(new Vector2(moveX, rect.center.y), Vector3.up, size, MoveColor, out moved))
                {
                    float half = (top.floatValue - bottom.floatValue) * 0.5f;
                    float middle = Mathf.Clamp(ToPercent(moved.y, view, snap), half, 1f - half);
                    bottom.floatValue = Snap(middle - half, snap);
                    top.floatValue = Snap(middle + half, snap);
                }
            }

            data.ApplyModifiedProperties();
        }

        private static bool Drag(Vector2 viewport, Vector3 direction, Vector2 size, Color color, out Vector2 moved)
        {
            Vector3 position = (viewport - Vector2.one * 0.5f) * size;
            Handles.color = color;

            EditorGUI.BeginChangeCheck();
            Vector3 dragged = Handles.Slider(position, direction, HandleUtility.GetHandleSize(position) * 0.09f, Handles.DotHandleCap, 0f);
            bool changed = EditorGUI.EndChangeCheck();

            moved = (Vector2)dragged / size + Vector2.one * 0.5f;
            return changed;
        }

        private static float ToPercent(float y, Rect view, float snap) => Mathf.Clamp01(Snap((y - view.yMin) / view.height, snap));

        private static float Snap(float value, float snap) => Mathf.Round(value / snap) * snap;
    }
}