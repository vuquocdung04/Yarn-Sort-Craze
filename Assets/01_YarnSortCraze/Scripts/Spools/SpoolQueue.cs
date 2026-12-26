using System;
using System.Collections.Generic;
using UnityEngine;

namespace YarnSortCraze
{
    public class SpoolQueue : MonoBehaviour
    {
        private const float EXAMPLE_ROW_WEIGHT = 10f;

        [SerializeField] private Spool spoolPrefab;
        [SerializeField] private Spool hugePrefab;
        [SerializeField] private SpoolLock lockPrefab;
        [SerializeField] private SpoolIce icePrefab;
        [SerializeField] private SpoolBox boxPrefab;

        private readonly List<List<QueueItem>> columns = new();
        private readonly List<QueueItem> items = new();
        private readonly List<Spool> spools = new();
        private readonly List<SpoolLock> locks = new();
        private readonly Dictionary<QueueItem, Vector2> places = new();
        private GamePlayConfigSO config;
        private int[] heads;
        private int[] nextRows;
        private int unlocking;

        public event Action Changed;

        public bool IsUnlocking => unlocking > 0;
        public IReadOnlyList<QueueItem> Items => items;
        public Vector3 Center => transform.TransformPoint(LocalCenter);
        public bool HasRemovable => spools.Exists(spool => !spool.IsBlocked);
        public bool CanShuffle => spools.FindAll(spool => spool.CanShuffle).Count > 1;
        private Vector3 LocalCenter => new(0f, 0f, config.frontZ - config.rowSpacing);

        public void Init(LevelData level, YarnColorCatalogSO catalog, GamePlayConfigSO gamePlayConfig)
        {
            config = gamePlayConfig;
            heads = new int[level.columns.Count];
            nextRows = new int[level.columns.Count];

            foreach (SpoolColumnData data in level.columns)
                columns.Add(new List<QueueItem>(data.spools.Count));

            for (int column = 0; column < columns.Count; column++)
            {
                List<SpoolData> data = level.columns[column].spools;

                for (int row = 0; row < data.Count; row++)
                {
                    if (data[row].hugeTail) AddHugeTail(column);
                    else if (data[row].padlock) AddLock(column);
                    else AddSpool(column, data[row], catalog, level.unitsPerCell);
                }
            }

            Settle();
        }

        private void Settle()
        {
            Arrange();

            foreach (QueueItem item in items) item.PlaceInQueue(GetPosition(item));
            OpenFronts(false);
        }

        private void AddLock(int column)
        {
            SpoolLock padlock = Instantiate(lockPrefab, transform);
            padlock.Init(config);
            locks.Add(padlock);
            items.Add(padlock);
            columns[column].Add(padlock);
        }

        private void AddSpool(int column, SpoolData data, YarnColorCatalogSO catalog, int unitsPerCell)
        {
            Spool spool = Instantiate(data.huge ? hugePrefab : spoolPrefab, transform);
            spool.Init(catalog.Find(data.color), data.count, unitsPerCell, config);
            if (data.mystery) spool.Hide();
            if (data.ice > 0) spool.AddCover(icePrefab, data.ice, NotifyChanged);
            if (data.box > 0) spool.AddCover(boxPrefab, data.box, NotifyChanged);
            spools.Add(spool);
            items.Add(spool);
            for (int i = 0; i < spool.Size; i++) columns[column].Add(spool);
        }

        public bool TryPick(Ray ray, out QueueItem picked)
        {
            picked = null;

            var plane = new Plane(Vector3.up, transform.position + Vector3.up * 0.75f);
            if (!plane.Raycast(ray, out float distance)) return false;

            Vector3 point = transform.InverseTransformPoint(ray.GetPoint(distance));

            foreach (QueueItem item in items)
            {
                Vector3 offset = point - GetPosition(item);
                if (Mathf.Abs(offset.x) > config.columnSpacing * item.Size * 0.5f) continue;
                if (Mathf.Abs(offset.z) > config.rowSpacing * item.Size * 0.5f) continue;

                picked = item;
                return true;
            }

            return false;
        }

        public Spool GetFront(int column)
        {
            if (column < 0 || column >= columns.Count || columns[column].Count == 0) return null;

            return columns[column][0] is Spool spool && CanTake(spool) ? spool : null;
        }

        public bool CanTake(QueueItem item) => IsFront(item) && !item.IsBlocked;

        public bool HasFrontFor(int freeSlots)
        {
            foreach (Spool spool in spools)
                if (CanTake(spool) && spool.Size <= freeSlots) return true;

            return false;
        }

        public Spool FindRemovable()
        {
            Spool nearest = null;

            foreach (Spool spool in spools)
            {
                if (spool.IsBlocked) continue;
                if (nearest == null || GetExampleOrder(spool) < GetExampleOrder(nearest)) nearest = spool;
            }

            return nearest;
        }

        public void Take(Spool taken)
        {
            spools.Remove(taken);
            Remove(taken);
            foreach (Spool spool in spools) spool.CountCover();

            Advance(config.pressDuration);
            NotifyChanged();
        }

        public bool TryTakeWaiting(YarnPicture picture, out Spool taken)
        {
            taken = null;
            int fewest = int.MaxValue;

            foreach (Spool spool in spools)
            {
                if (spool.Size > 1 || !CanTake(spool)) continue;

                int count = picture.CountColor(spool.Color, config.reachRows);
                if (count >= fewest) continue;

                taken = spool;
                fewest = count;
            }

            if (taken == null) return false;

            spools.Remove(taken);
            Remove(taken);
            Settle();
            return true;
        }

        public void Shuffle(YarnPicture picture)
        {
            var spots = new List<Vector2Int>();
            var fronts = new List<int>();
            var picks = new List<Spool>();

            for (int column = 0; column < columns.Count; column++)
            {
                for (int index = 0; index < columns[column].Count; index++)
                {
                    if (columns[column][index] is not Spool spool || !spool.CanShuffle) continue;

                    if (IsFront(spool)) fronts.Add(picks.Count);
                    spots.Add(new Vector2Int(column, index));
                    picks.Add(spool);
                }
            }

            for (int i = picks.Count - 1; i > 0; i--) Swap(picks, i, UnityEngine.Random.Range(0, i));

            BringMainColorToFront(picks, fronts, picture);
            for (int i = 0; i < picks.Count; i++) columns[spots[i].x][spots[i].y] = picks[i];

            Arrange();
            foreach (Spool spool in picks) MoveShuffled(spool);
        }

        public void EndShuffle() => OpenFronts(true);

        public bool TryClaimLock(float x, out SpoolLock claimed)
        {
            claimed = null;

            foreach (SpoolLock padlock in locks)
            {
                if (!padlock.NeedsKey) continue;
                if (claimed == null || IsNearer(GetPosition(padlock), GetPosition(claimed), x)) claimed = padlock;
            }

            if (claimed == null) return false;

            claimed.ClaimKey();
            unlocking++;
            return true;
        }

        public void Unlock(SpoolLock padlock)
        {
            padlock.Open(() =>
            {
                unlocking--;
                locks.Remove(padlock);
                Remove(padlock);
                Advance(0f);
            });
        }

        private float GetExampleOrder(Spool spool) => Mathf.Abs(places[spool].y - 1f) * EXAMPLE_ROW_WEIGHT + Mathf.Abs(GetPosition(spool).x);

        private void NotifyChanged() => Changed?.Invoke();

        private void BringMainColorToFront(List<Spool> picks, List<int> fronts, YarnPicture picture)
        {
            int best = -1;
            int bestCount = 0;

            for (int i = 0; i < picks.Count; i++)
            {
                int count = picture.CountColor(picks[i].Color, config.reachRows);
                if (count <= bestCount) continue;

                best = i;
                bestCount = count;
            }

            if (best < 0 || fronts.Count == 0 || fronts.Exists(front => picks[front].Color == picks[best].Color)) return;

            Swap(picks, best, fronts[UnityEngine.Random.Range(0, fronts.Count)]);
        }

        private void MoveShuffled(Spool spool)
        {
            Vector3 position = GetPosition(spool);
            float hiddenZ = config.frontZ - config.shuffleRows * config.rowSpacing;

            if (position.z <= hiddenZ && spool.transform.localPosition.z <= hiddenZ) spool.PlaceInQueue(position);
            else spool.Swirl(position, LocalCenter);
        }

        private static void Swap(List<Spool> list, int first, int second) => (list[first], list[second]) = (list[second], list[first]);

        private void Remove(QueueItem removed)
        {
            items.Remove(removed);
            foreach (List<QueueItem> column in columns) column.RemoveAll(item => item == removed);
        }

        private void Advance(float delay)
        {
            Arrange();

            foreach (QueueItem item in items) item.MoveInQueue(GetPosition(item), config.advanceDuration, delay);
            OpenFronts(true);
        }

        private void OpenFronts(bool animate)
        {
            foreach (Spool spool in spools)
                if (CanTake(spool)) spool.Open(animate);
        }

        private static bool IsNearer(Vector3 position, Vector3 other, float x)
        {
            if (!Mathf.Approximately(position.z, other.z)) return position.z > other.z;

            return Mathf.Abs(position.x - x) < Mathf.Abs(other.x - x);
        }

        private void AddHugeTail(int column)
        {
            foreach (QueueItem item in columns[column - 1])
            {
                if (item.Size == 1 || columns[column].Contains(item)) continue;
                if (column > 1 && columns[column - 2].Contains(item)) continue;

                columns[column].Add(item);
                columns[column].Add(item);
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
            QueueItem item = columns[column][heads[column]];

            if (item.Size == 1)
            {
                places[item] = new Vector2(column, nextRows[column]++);
                heads[column]++;
                return true;
            }

            int right = column + 1;
            if (right >= columns.Count || heads[right] >= columns[right].Count || columns[right][heads[right]] != item) return false;

            int row = Mathf.Max(nextRows[column], nextRows[right]);
            places[item] = new Vector2(column + 0.5f, row + 0.5f);
            nextRows[column] = nextRows[right] = row + item.Size;
            heads[column] += item.Size;
            heads[right] += item.Size;
            return true;
        }

        private bool IsFront(QueueItem item) => places[item].y < 1f;

        private Vector3 GetPosition(QueueItem item)
        {
            Vector2 place = places[item];
            float x = (place.x - (columns.Count - 1) * 0.5f) * config.columnSpacing;
            return new Vector3(x, 0f, config.frontZ - place.y * config.rowSpacing);
        }
    }
}
