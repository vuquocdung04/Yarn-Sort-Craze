using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class YarnPicture : MonoBehaviour
    {
        private static readonly int PullTexId = Shader.PropertyToID("_PullTex");
        private static readonly int ViewRowsId = Shader.PropertyToID("_ViewRows");
        private static readonly int FringeId = Shader.PropertyToID("_Fringe");

        [SerializeField] private RawImage image;
        [SerializeField] private Material material;

        private YarnColorEntry[] cells;
        private Color32[] pixels;
        private int[] counts;
        private Vector2[] pulls;
        private Texture2D colorTexture;
        private Texture2D pullTexture;
        private Material runtimeMaterial;
        private float viewRows;
        private int shownRows;
        private float fringe;
        private bool cellsDirty;
        private bool pullsDirty;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int TotalCells { get; private set; }
        public float CellSize => image.rectTransform.rect.width * image.rectTransform.lossyScale.x / Width;

        public void Init(LevelData level, YarnColorCatalogSO catalog)
        {
            Width = level.width;
            Height = level.height + level.stripes.Count * level.stripeRows;
            viewRows = level.viewRows > 0 ? level.viewRows : level.height;
            shownRows = Mathf.Min(Height, Mathf.CeilToInt(viewRows) + 2);
            cells = new YarnColorEntry[Width * Height];
            pixels = new Color32[Width * shownRows];
            counts = new int[Width];
            pulls = new Vector2[Width];

            var palette = new Dictionary<char, YarnColorEntry>();
            foreach (PaletteData entry in level.palette)
                palette[entry.key[0]] = catalog.Find(entry.color);

            for (int y = 0; y < Height; y++)
            {
                bool inPicture = y < level.height;
                string row = inPicture ? level.rows[level.height - 1 - y] : level.stripes[(y - level.height) / level.stripeRows];

                for (int x = 0; x < Width; x++)
                {
                    if (!palette.TryGetValue(row[x * row.Length / Width], out YarnColorEntry entry)) continue;

                    cells[y * Width + x] = entry;
                    if (y < shownRows) pixels[y * Width + x] = entry.color;
                    TotalCells++;
                }
            }

            colorTexture = new Texture2D(Width, shownRows, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            pullTexture = new Texture2D(Width, 1, TextureFormat.RGFloat, false, true)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            runtimeMaterial = new Material(material);
            runtimeMaterial.SetTexture(PullTexId, pullTexture);
            fringe = runtimeMaterial.GetFloat(FringeId);
            runtimeMaterial.SetFloat(ViewRowsId, viewRows);

            image.texture = colorTexture;
            image.material = runtimeMaterial;

            for (int x = 0; x < Width; x++)
            {
                counts[x] = Height;
                TrimBottom(x);
            }

            cellsDirty = true;
            pullsDirty = true;
            Apply();
        }

        public YarnColorEntry GetCell(int column, int row) => row < counts[column] ? cells[row * Width + column] : null;

        public int GetRun(int column, int row)
        {
            YarnColorEntry color = GetCell(column, row);
            int end = row;
            while (end < counts[column] && cells[end * Width + column] == color) end++;
            return end - row;
        }

        public int FindReach(YarnColorEntry color, int wanted)
        {
            for (int row = 0; row < Height; row++)
                for (int column = 0; column < Width; column++)
                    if (GetCell(column, row) == color && --wanted <= 0) return row + 1;

            return Height;
        }

        public int CountColor(YarnColorEntry color, int rows)
        {
            int count = 0;
            for (int row = 0; row < Mathf.Min(rows, Height); row++)
                for (int column = 0; column < Width; column++)
                    if (GetCell(column, row) == color) count++;

            return count;
        }

        public float ClampToView(float row) => Mathf.Min(row, viewRows);

        public int RemoveAt(int column, int row)
        {
            int before = counts[column];
            RemoveCell(column, row);
            if (row == 0) TrimBottom(column);
            SetProgress(column, row, 0f);
            return before - counts[column];
        }

        public void SetProgress(int column, int row, float progress)
        {
            pulls[column] = new Vector2(row, progress);
            pullsDirty = true;
        }

        public void Apply()
        {
            if (cellsDirty)
            {
                cellsDirty = false;
                colorTexture.SetPixels32(pixels);
                colorTexture.Apply(false);
            }

            if (!pullsDirty) return;

            pullsDirty = false;
            pullTexture.SetPixelData(pulls, 0);
            pullTexture.Apply(false);
        }

        public Vector3 GetPoint(float column, float row)
        {
            RectTransform rectTransform = image.rectTransform;
            Rect rect = rectTransform.rect;
            float x = rect.xMin + rect.width * (column + 0.5f) / Width;
            float y = rect.yMin + rect.height * (row + fringe) / (viewRows + fringe);
            return rectTransform.TransformPoint(new Vector3(x, y, 0f));
        }

        private void RemoveCell(int column, int row)
        {
            int last = --counts[column];

            for (int y = row; y < last; y++)
            {
                int index = y * Width + column;
                cells[index] = cells[index + Width];
                if (y < shownRows) pixels[index] = cells[index] != null ? cells[index].color : default;
            }

            cells[last * Width + column] = null;
            if (last < shownRows) pixels[last * Width + column] = default;
            cellsDirty = true;
        }

        private void TrimBottom(int column)
        {
            while (counts[column] > 0 && cells[column] == null) RemoveCell(column, 0);
        }

        private void OnDestroy()
        {
            if (colorTexture != null) Destroy(colorTexture);
            if (pullTexture != null) Destroy(pullTexture);
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }
    }
}
