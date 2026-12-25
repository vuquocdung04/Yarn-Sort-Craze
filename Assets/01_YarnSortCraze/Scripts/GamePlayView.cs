using UnityEngine;

namespace YarnSortCraze
{
    public class GamePlayView : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private Camera worldCamera;
        [SerializeField] private float orthographicSize = 9.2f;
        [SerializeField] private Vector2 referenceResolution = new(1080f, 1920f);

        [Header("Picture")]
        [SerializeField] private RectTransform picture;
        [SerializeField] private float pictureTop = 929f;
        [SerializeField] private float pictureBottom = -27f;
        [SerializeField] private float topBarHeight = 200f;

        public void Init()
        {
            Fit((float)Screen.width / Screen.height, Screen.height - Screen.safeArea.yMax);
        }

        public void Fit(float aspect, float topInsetPixels)
        {
            float heightRatio = Mathf.Max(1f, referenceResolution.x / referenceResolution.y / aspect);
            worldCamera.orthographicSize = orthographicSize * heightRatio;

            float canvasHeight = referenceResolution.y * heightRatio;
            float topInset = topInsetPixels * canvasHeight / worldCamera.pixelHeight;
            float top = Mathf.Min(pictureTop, canvasHeight * 0.5f - topInset - topBarHeight);
            float scale = (top - pictureBottom) / (pictureTop - pictureBottom);

            picture.localScale = new Vector3(scale, scale, 1f);
            picture.anchoredPosition = new Vector2(0f, pictureBottom);
        }
    }
}
