using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class YarnPreview : MonoBehaviour
    {
        private static readonly int ViewRowsId = Shader.PropertyToID("_ViewRows");
        private static readonly int FringeId = Shader.PropertyToID("_Fringe");
        private static readonly int ArchId = Shader.PropertyToID("_Arch");

        [SerializeField] private RawImage image;
        [SerializeField] private Material material;
        [SerializeField] private RectTransform frame;
        [SerializeField] private Vector2 maxSize = new(496f, 783f);

        private Texture2D texture;
        private Material runtimeMaterial;

        public void Init(LevelData level, YarnColorCatalogSO catalog)
        {
            Release();

            texture = CreateTexture(level, catalog);
            runtimeMaterial = new Material(material);
            runtimeMaterial.SetFloat(FringeId, 0.001f);
            runtimeMaterial.SetFloat(ViewRowsId, level.height - runtimeMaterial.GetFloat(ArchId));

            image.texture = texture;
            image.material = runtimeMaterial;

            float scale = Mathf.Min(maxSize.x / level.width, maxSize.y / level.height);
            frame.sizeDelta = new Vector2(level.width, level.height) * scale;
        }

        public static Texture2D CreateTexture(LevelData level, YarnColorCatalogSO catalog)
        {
            var palette = new Dictionary<char, Color32>();
            foreach (PaletteData entry in level.palette)
                palette[entry.key[0]] = catalog.Find(entry.color).color;

            var pixels = new Color32[level.width * level.height];

            for (int y = 0; y < level.height; y++)
            {
                string row = level.rows[level.height - 1 - y];
                for (int x = 0; x < level.width; x++)
                    if (palette.TryGetValue(row[x * row.Length / level.width], out Color32 color)) pixels[y * level.width + x] = color;
            }

            var texture = new Texture2D(level.width, level.height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        private void Release()
        {
            if (texture != null) Destroy(texture);
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }

        private void OnDestroy() => Release();
    }
}
