using System.Collections.Generic;
using UnityEngine;

namespace YarnSortCraze
{
    public class PictureKeys : MonoBehaviour
    {
        private class Hanging
        {
            public PictureKey Key;
            public int Column;
            public int FirstColumn;
            public int[] RowsBelow;
            public float Row;
        }

        private const float VIEW_DISTANCE = 8f;
        private const float WIDTH_PER_LENGTH = 0.48f;

        [SerializeField] private PictureKey keyPrefab;

        private readonly List<Hanging> hangings = new();
        private YarnPicture picture;
        private Transform view;
        private SpoolQueue queue;
        private GamePlayConfigSO config;

        public void Init(LevelData level, YarnPicture yarnPicture, Camera worldCamera, SpoolQueue spoolQueue, GamePlayConfigSO gamePlayConfig)
        {
            picture = yarnPicture;
            view = worldCamera.transform;
            queue = spoolQueue;
            config = gamePlayConfig;

            foreach (KeyData data in level.keys)
            {
                int first = Mathf.Max(0, data.column - config.keyColumns / 2);
                int last = Mathf.Min(picture.Width - 1, data.column + config.keyColumns / 2);
                var rowsBelow = new int[last - first + 1];
                System.Array.Fill(rowsBelow, data.row);

                PictureKey key = Instantiate(keyPrefab, transform);
                key.Init(config, data.column * 2 < picture.Width ? -config.keyTilt : config.keyTilt);
                hangings.Add(new Hanging { Key = key, Column = data.column, FirstColumn = first, RowsBelow = rowsBelow, Row = data.row });
            }

            Tick(0f);
        }

        public void Sink(int column, int row, int cells)
        {
            for (int i = hangings.Count - 1; i >= 0; i--)
            {
                Hanging hanging = hangings[i];
                int index = column - hanging.FirstColumn;
                if (index < 0 || index >= hanging.RowsBelow.Length || row >= hanging.RowsBelow[index]) continue;

                hanging.RowsBelow[index] = Mathf.Max(row, hanging.RowsBelow[index] - cells);
                if (Mathf.Max(hanging.RowsBelow) > 0) continue;

                hangings.RemoveAt(i);
                Drop(hanging.Key);
            }
        }

        public void Tick(float deltaTime)
        {
            if (hangings.Count == 0) return;

            float tilt = Mathf.Abs(config.keyTilt) * Mathf.Deg2Rad;
            float halfWidth = config.keyLength * (Mathf.Sin(tilt) + WIDTH_PER_LENGTH * Mathf.Cos(tilt)) * 0.5f;
            float halfHeight = config.keyLength * (Mathf.Cos(tilt) + WIDTH_PER_LENGTH * Mathf.Sin(tilt)) * 0.5f;

            foreach (Hanging hanging in hangings)
            {
                hanging.Row = Mathf.MoveTowards(hanging.Row, Mathf.Max(hanging.RowsBelow), config.keySinkSpeed * deltaTime);
                float column = Mathf.Clamp(hanging.Column, halfWidth, picture.Width - 1 - halfWidth);
                Vector3 position = picture.GetPoint(column, hanging.Row + halfHeight);
                position += view.forward * (VIEW_DISTANCE - Vector3.Dot(position - view.position, view.forward));
                hanging.Key.Place(position, view.rotation, config.keyLength * picture.CellSize);
            }
        }

        private void Drop(PictureKey key)
        {
            if (queue.TryClaimLock(key.transform.position.x, out SpoolLock padlock)) key.FallTo(padlock.KeySlot, padlock.Hit, () => queue.Unlock(padlock));
            else key.gameObject.SetActive(false);
        }
    }
}
