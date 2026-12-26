using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class MagnetTool : SpoolTool
    {
        [SerializeField] private RectTransform body;
        [SerializeField] private Image[] glows;
        [SerializeField, Range(0f, 1f)] private float glowMin = 0.3f;
        [SerializeField] private float glowPerSecond = 4f;
        [SerializeField] private float shakeAngle = 4f;
        [SerializeField] private float shakePerSecond = 9f;

        private float time;

        protected override void Setup(Spool target)
        {
            time = 0f;
            Pose();
        }

        protected override void Tick(float deltaTime)
        {
            time += deltaTime;
            Pose();
        }

        private void Pose()
        {
            float glow = Mathf.Lerp(glowMin, 1f, 0.5f - 0.5f * Mathf.Cos(time * glowPerSecond * Mathf.PI * 2f));
            foreach (Image image in glows) image.color = new Color(1f, 1f, 1f, glow);

            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * shakePerSecond * Mathf.PI * 2f) * shakeAngle);
        }
    }
}
