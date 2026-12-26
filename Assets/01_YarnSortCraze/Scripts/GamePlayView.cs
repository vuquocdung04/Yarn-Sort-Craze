using Core.GameUI.Util;
using UnityEngine;

namespace YarnSortCraze
{
    public class GamePlayView : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private Camera worldCamera;
        [SerializeField] private float orthographicSize = 9.2f;
        [SerializeField] private Vector2 referenceResolution = new(1080f, 1920f);

        [Header("Level")]
        [Tooltip("Vùng màn hình dành cho level. Chọn object này rồi kéo các cạnh trong Scene view để chỉnh.")]
        [SerializeField] private ScreenArea levelArea;
        [SerializeField] private RectTransform picture;
        [SerializeField] private float pictureTop = 929f;
        [SerializeField] private float pictureBottom = -27f;
        [Tooltip("Hình không nhỏ hơn mức này. Vùng quá thấp thì thu nhỏ cả level.")]
        [SerializeField] private float minPictureHeight = 787f;
        [Tooltip("Phần khay chờ và hàng cuộn luôn phải thấy, tính từ mép dưới của hình.")]
        [SerializeField] private float boardHeight = 806f;

        [Header("Bottom Bar")]
        [SerializeField] private RectTransform bottomBar;
        [SerializeField] private RectTransform bottomContent;
        [SerializeField] private float bottomBarHeight = 127f;

        private Vector3 cameraHome;

        public float BottomInset { get; private set; }

        public void Init()
        {
            cameraHome = worldCamera.transform.position;
            levelArea.Init();
            levelArea.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (levelArea != null) levelArea.Changed -= Refresh;
        }

        public void Fit(float aspect, Rect safeViewport)
        {
            float canvasHeight = Mathf.Max(referenceResolution.y, referenceResolution.x / aspect);
            FitLevel(aspect, levelArea.ViewportRect(safeViewport), canvasHeight);
            FitBottomBar(safeViewport.yMin * canvasHeight);
        }

        private void Refresh() => Fit((float)Screen.width / Screen.height, ScreenArea.SafeViewport);

        private void FitLevel(float aspect, Rect area, float canvasHeight)
        {
            if (area.width <= 0f || area.height <= 0f) return;

            float fullHeight = pictureTop - pictureBottom;
            float screenHeight = Mathf.Max(referenceResolution.x / (area.width * aspect), (minPictureHeight + boardHeight) / area.height);
            float height = Mathf.Min(fullHeight, area.height * screenHeight - boardHeight);
            var bottom = new Vector2((area.center.x - 0.5f) * screenHeight * aspect, (area.yMax - 0.5f) * screenHeight - height);

            float unitsPerPixel = 2f * orthographicSize / referenceResolution.y;
            Transform view = worldCamera.transform;
            worldCamera.orthographicSize = screenHeight * unitsPerPixel * 0.5f;
            view.position = cameraHome + (view.up * (pictureBottom - bottom.y) - view.right * bottom.x) * unitsPerPixel;

            float canvasScale = canvasHeight / screenHeight;
            float scale = height / fullHeight * canvasScale;
            picture.localScale = new Vector3(scale, scale, 1f);
            picture.anchoredPosition = bottom * canvasScale;
        }

        private void FitBottomBar(float inset)
        {
            BottomInset = inset;

            float height = bottomBarHeight + inset;
            bottomBar.sizeDelta = new Vector2(bottomBar.sizeDelta.x, height);
            bottomBar.anchoredPosition = new Vector2(bottomBar.anchoredPosition.x, height * bottomBar.pivot.y);
            bottomContent.offsetMin = new Vector2(bottomContent.offsetMin.x, inset);
        }
    }
}