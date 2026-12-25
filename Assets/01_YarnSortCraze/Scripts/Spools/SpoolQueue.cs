using System;
using System.Collections.Generic;
using UnityEngine;

namespace YarnSortCraze
{
    public class SpoolQueue : MonoBehaviour
    {
        [SerializeField] private Spool spoolPrefab;
        [SerializeField] private Spool hugePrefab;
        [SerializeField] private SpoolLock lockPrefab;
        [SerializeField] private SpoolIce icePrefab;
        [SerializeField] private SpoolBox boxPrefab;

        private readonly List<List<Spool>> columns = new();
        private readonly List<Spool> spools = new();
        private readonly Dictionary<Spool, Vector2> places = new();
        private GamePlayConfigSO config;
        private int[] heads;
        private int[] nextRows;
        private int unlocking;

        public bool IsUnlocking => unlocking > 0;

        public void Init(LevelData level, YarnColorCatalogSO catalog, GamePlayConfigSO gamePlayConfig)
        {
            config = gamePlayConfig;
            heads = new int[level.columns.Count];
            nextRows = new int[level.columns.Count];

            foreach (SpoolColumnData data in level.columns)
                columns.Add(new List<Spool>(data.spools.Count));

            for (int column = 0; column < columns.Count; column++)
            {
                List<SpoolData> data = level.columns[column].spools;

                for (int row = 0; row < data.Count; row++)
                {
                    if (data[row].hugeTail)
                    {
                        AddHugeTail(column);
                        continue;
                    }

                    Spool spool = Instantiate(data[row].huge ? hugePrefab : spoolPrefab, transform);
                    spool.Init(catalog.Find(data[row].color), data[row].count, level.unitsPerCell, config);
                    if (data[row].locked) spool.AddLock(lockPrefab);
                    if (data[row].mystery) spool.Hide();
                    if (data[row].ice > 0) spool.AddCover(icePrefab, data[row].ice);
                    if (data[row].box > 0) spool.AddCover(boxPrefab, data[row].box);
                    spools.Add(spool);
                    columns[column].Add(spool);
                    if (data[row].huge) columns[column].Add(spool);
                }
            }

            Arrange();

            foreach (Spool spool in spools)
            {
                spool.transform.localPosition = GetPosition(spool);
                if (CanTake(spool)) spool.Open(false);
            }
        }

        public bool TryPick(Ray ray, out Spool picked)
        {
            picked = null;

            var plane = new Plane(Vector3.up, transform.position + Vector3.up * 0.75f);
            if (!plane.Raycast(ray, out float distance)) return false;

            Vector3 point = transform.InverseTransformPoint(ray.GetPoint(distance));

            foreach (Spool spool in spools)
            {
                if (!IsFront(spool) && !spool.IsBlocked) continue;

                Vector3 offset = point - GetPosition(spool);
                if (Mathf.Abs(offset.x) > config.columnSpacing * spool.Size * 0.5f) continue;
                if (Mathf.Abs(offset.z) > config.rowSpacing * spool.Size * 0.5f) continue;

                picked = spool;
                return true;
            }

            return false;
        }

        public Spool GetFront(int column)
        {
            if (column < 0 || column >= columns.Count || columns[column].Count == 0) return null;

            Spool spool = columns[column][0];
            return CanTake(spool) ? spool : null;
        }

        public bool HasFrontFor(int freeSlots)
        {
            foreach (Spool spool in spools)
                if (CanTake(spool) && spool.Size <= freeSlots) return true;

            return false;
        }

        public void Take(Spool taken)
        {
            spools.Remove(taken);
            foreach (List<Spool> column in columns) column.RemoveAll(spool => spool == taken);
            foreach (Spool spool in spools) spool.CountCover();

            Advance();
        }

        public bool TryClaimLock(float x, out Spool locked)
        {
            locked = null;

            foreach (Spool spool in spools)
            {
                if (!spool.NeedsKey) continue;
                if (locked == null || IsNearer(GetPosition(spool), GetPosition(locked), x)) locked = spool;
            }

            if (locked == null) return false;

            locked.ClaimKey();
            unlocking++;
            return true;
        }

        public void Unlock(Spool locked)
        {
            locked.Unlock(() =>
            {
                unlocking--;
                Advance();
            });
        }

        private void Advance()
        {
            Arrange();

            foreach (Spool spool in spools)
            {
                spool.MoveInQueue(GetPosition(spool));
                if (CanTake(spool)) spool.Open(true);
            }
        }

        private static bool IsNearer(Vector3 position, Vector3 other, float x)
        {
            if (!Mathf.Approximately(position.z, other.z)) return position.z > other.z;

            return Mathf.Abs(position.x - x) < Mathf.Abs(other.x - x);
        }

        private void AddHugeTail(int column)
        {
            foreach (Spool spool in columns[column - 1])
            {
                if (spool.Size == 1 || columns[column].Contains(spool)) continue;
                if (column > 1 && columns[column - 2].Contains(spool)) continue;

                columns[column].Add(spool);
                columns[column].Add(spool);
                return;
            }
        }

        private void Arrange()
        {
            places.Clear();
            Array.Clear(heads, 0, heads.Length);
            Array.Clear(nextRows, 0, nextRows.Length);

            bool moved = true;
            while (moved)
            {
                moved = false;

                for (int column = 0; column < columns.Count; column++)
                {
                    while (heads[column] < columns[column].Count && TryPlace(column)) moved = true;
                }
            }
        }

        private bool TryPlace(int column)
        {
            Spool spool = columns[column][heads[column]];

            if (spool.Size == 1)
            {
                places[spool] = new Vector2(column, nextRows[column]++);
                heads[column]++;
                return true;
            }

            int right = column + 1;
            if (right >= columns.Count || heads[right] >= columns[right].Count || columns[right][heads[right]] != spool) return false;

            int row = Mathf.Max(nextRows[column], nextRows[right]);
            places[spool] = new Vector2(column + 0.5f, row + 0.5f);
            nextRows[column] = nextRows[right] = row + spool.Size;
            heads[column] += spool.Size;
            heads[right] += spool.Size;
            return true;
        }

        private bool IsFront(Spool spool) => places[spool].y < 1f;

        private bool CanTake(Spool spool) => IsFront(spool) && !spool.IsBlocked;

        private Vector3 GetPosition(Spool spool)
        {
            Vector2 place = places[spool];
            float x = (place.x - (columns.Count - 1) * 0.5f) * config.columnSpacing;
            return new Vector3(x, 0f, config.frontZ - place.y * config.rowSpacing);
        }
    }
}
