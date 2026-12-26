using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class ReelTool : SpoolTool
    {
        [Header("Drum")]
        [SerializeField] private Image drum;
        [SerializeField] private Sprite[] drumFrames;

        [Header("Crank")]
        [SerializeField] private RectTransform arm;
        [SerializeField] private RectTransform knob;
        [SerializeField] private float crankLength = 86f;
        [Tooltip("Vòng quay của tay cầm nhìn nghiêng nên bề ngang bị ép lại.")]
        [SerializeField, Range(0.1f, 1f)] private float crankSquash = 0.61f;
        [SerializeField] private float turnsPerSecond = 2.3f;

        private float turns;

        protected override void Setup(Spool target)
        {
            drum.color = target.Color.color;
            turns = 0f;
            Pose();
        }

        protected override void Tick(float deltaTime)
        {
            turns = Mathf.Repeat(turns + deltaTime * turnsPerSecond, 1f);
            Pose();
        }

        private void Pose()
        {
            float angle = turns * Mathf.PI * 2f;
            Vector2 reach = new Vector2(-Mathf.Sin(angle) * crankSquash, -Mathf.Cos(angle)) * crankLength;

            arm.localRotation = Quaternion.FromToRotation(Vector3.down, reach);
            arm.localScale = new Vector3(1f, reach.magnitude / crankLength, 1f);
            knob.anchoredPosition = arm.anchoredPosition + reach;
            drum.sprite = drumFrames[Mathf.Min((int)(turns * drumFrames.Length), drumFrames.Length - 1)];
        }
    }
}
