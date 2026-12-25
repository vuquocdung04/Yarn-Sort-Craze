using UnityEngine;

namespace YarnSortCraze
{
    public static class RectTransformEx
    {
        public static Vector3 Project(this RectTransform layer, Vector3 worldPoint)
        {
            Vector3 forward = layer.forward;
            return worldPoint + forward * Vector3.Dot(layer.position - worldPoint, forward);
        }
    }
}
