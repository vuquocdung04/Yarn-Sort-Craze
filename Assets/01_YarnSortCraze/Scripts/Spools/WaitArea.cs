using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace YarnSortCraze
{
    public class WaitArea : MonoBehaviour
    {
        private const int MERGE_COUNT = 3;
        private const float PICK_DEPTH = 1.2f;

        [SerializeField] private Transform[] slots;
        [SerializeField] private Transform addSlot;
        [SerializeField] private Button btnAddSlot;
        [SerializeField] private SlotWarning warning;
        [SerializeField] private float spoolZ = -1.95f;

        private readonly List<Spool> landed = new();
        private readonly List<int> sameColorSlots = new();
        private Spool[] spools;
        private Action<Spool, Spool> onMerged;
        private float hugeOffset;
        private float slotPopDuration;
        private float slotPunch;
        private float slotPunchDuration;
        private Spool guest;

        public event Action Changed;

        public int FreeSlots { get; private set; }
        public bool CanRevive => landed.Count > 0;
        public bool HasGuest => guest != null;
        public bool HasBoostable => landed.Exists(CanBoost);
        public bool IsMerging => landed.Exists(spool => spool.IsMerging);
        public IReadOnlyList<Spool> Spools => spools;

        public int Reach
        {
            get
            {
                int reach = 0;
                foreach (Spool spool in landed) reach = Mathf.Max(reach, spool.Reach);
                return reach;
            }
        }

        public bool IsSettled
        {
            get
            {
                if (guest != null && !landed.Contains(guest)) return false;

                foreach (Spool spool in spools)
                    if (spool != null && !landed.Contains(spool)) return false;

                return true;
            }
        }

        public void Init(LevelData level, GamePlayConfigSO config, Action<Spool, Spool> merged, Action addSlotClicked)
        {
            onMerged = merged;
            hugeOffset = config.hugeWaitOffset;
            slotPopDuration = config.extraSlotPopDuration;
            slotPunch = config.slotPunch;
            slotPunchDuration = config.landDuration;
            btnAddSlot.onClick.AddListener(addSlotClicked.Invoke);
            warning.Init(config);

            int count = Mathf.Min(level.slots, slots.Length);
            spools = new Spool[count];
            FreeSlots = count;

            bool canAdd = level.hasAddSlot && count < slots.Length;
            float spacing = slots[1].position.x - slots[0].position.x;
            float left = -spacing * (count + (canAdd ? 1 : 0) - 1) * 0.5f;

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].gameObject.SetActive(i < count);
                SetX(slots[i], left + spacing * i);
            }

            addSlot.gameObject.SetActive(canAdd);
            SetX(addSlot, left + spacing * count);
        }

        public void AddSlot()
        {
            Transform added = slots[spools.Length];
            Array.Resize(ref spools, spools.Length + 1);
            FreeSlots++;

            addSlot.gameObject.SetActive(false);
            added.gameObject.SetActive(true);
            added.DOScale(0f, slotPopDuration).From().SetEase(Ease.OutBack).SetLink(added.gameObject);
            RefreshWarning();
        }

        public void Tick(float deltaTime)
        {
            foreach (Spool spool in landed) spool.Tick(deltaTime);
        }

        public bool TryGetFreeSlot(int size, out int slot)
        {
            slot = -1;
            if (FreeSlots < size) return false;

            slot = FindGap(size);
            if (slot >= 0) return true;
            if (!IsSettled) return false;

            ShiftLeft();
            slot = FindGap(size);
            return slot >= 0;
        }

        public void Place(Spool spool)
        {
            int slot = FindGap(spool.Size);
            Occupy(spool, slot);
            landed.Add(spool);
            spool.PlaceInWaitArea(GetPosition(slot, spool.Size));
        }

        public void Receive(Spool spool, int slot)
        {
            Occupy(spool, slot);
            spool.JumpTo(GetPosition(slot, spool.Size), () => OnLanded(spool, slot));
            RefreshWarning();
        }

        public void ReceiveGuest(Spool spool, Vector3 position, Action onLanded)
        {
            guest = spool;
            Changed?.Invoke();
            spool.JumpTo(position, () =>
            {
                landed.Add(spool);
                onLanded();
            });
        }

        public Spool FindBoostable() => landed.Find(CanBoost);

        public static bool CanBoost(Spool spool) => spool.Size == 1 && !spool.IsBoosted;

        public bool TryPick(Ray ray, out Spool picked)
        {
            picked = null;

            var plane = new Plane(Vector3.up, Vector3.up * 0.75f);
            if (!plane.Raycast(ray, out float distance)) return false;

            Vector3 point = ray.GetPoint(distance);
            float halfSlot = (slots[1].position.x - slots[0].position.x) * 0.5f;
            picked = landed.Find(IsHit);
            return picked != null;

            bool IsHit(Spool spool)
            {
                Vector3 offset = point - spool.transform.position;
                return !spool.IsBoosted && Mathf.Abs(offset.x) < halfSlot * spool.Size && Mathf.Abs(offset.z) < PICK_DEPTH;
            }
        }

        public bool HasColor(YarnColorEntry color, int row)
        {
            foreach (Spool spool in landed)
                if (spool.Color == color && row < spool.Reach) return true;

            return false;
        }

        public int Reserve(YarnColorEntry color, int row, int wanted, out Spool spool)
        {
            foreach (Spool candidate in landed)
            {
                if (candidate.Color != color || row >= candidate.Reach) continue;

                int granted = candidate.Reserve(wanted);
                if (granted == 0) continue;

                spool = candidate;
                return granted;
            }

            spool = null;
            return 0;
        }

        public void RefreshReach(YarnPicture picture)
        {
            foreach (Spool spool in landed)
                if (spool.NeedsReach) spool.ExtendReach(picture.FindReach(spool.Color, CountCellsLeft(spool.Color)));
        }

        public void Revive(int count, float speed, SpoolQueue queue)
        {
            int freeSlots = FreeSlots;

            for (int i = 0; i < landed.Count; i++)
            {
                if (i >= count && !IsTooTight(freeSlots, queue)) break;

                landed[i].Boost(speed);
                freeSlots += landed[i].Size;
            }

            Changed?.Invoke();
        }

        public void Release(Spool spool)
        {
            if (spool == guest) guest = null;
            landed.Remove(spool);
            Clear(spool);
            spool.Finish();
            RefreshWarning();
            Changed?.Invoke();
        }

        private void Occupy(Spool spool, int slot)
        {
            for (int i = 0; i < spool.Size; i++) spools[slot + i] = spool;
            FreeSlots -= spool.Size;
        }

        private bool IsTooTight(int freeSlots, SpoolQueue queue) => !queue.HasFrontFor(freeSlots) && queue.HasFrontFor(spools.Length);

        private int CountCellsLeft(YarnColorEntry color)
        {
            int count = 0;
            foreach (Spool spool in landed)
                if (spool.Color == color) count += spool.CellsLeft;

            return count;
        }

        private void OnLanded(Spool spool, int slot)
        {
            landed.Add(spool);
            spool.PlayTapFx();
            for (int i = 0; i < spool.Size; i++) PunchSlot(slots[slot + i]);
            TryMerge(spool.Color);
            RefreshWarning();
            Changed?.Invoke();
        }

        private void PunchSlot(Transform slot)
        {
            slot.DOKill(true);
            slot.DOPunchScale(slot.localScale * slotPunch, slotPunchDuration, 4, 0.5f).SetLink(slot.gameObject);
        }

        private void RefreshWarning()
        {
            int slot = FreeSlots == 1 ? FindGap(1) : -1;
            if (slot != warning.Slot && !IsSettled) slot = -1;

            if (slot >= 0) warning.Show(slot, slots[slot].position);
            else warning.Hide();
        }

        private void TryMerge(YarnColorEntry color)
        {
            sameColorSlots.Clear();

            for (int i = 0; i < spools.Length && sameColorSlots.Count < MERGE_COUNT; i++)
                if (spools[i] != null && spools[i].Size == 1 && spools[i].Color == color && landed.Contains(spools[i])) sameColorSlots.Add(i);

            if (sameColorSlots.Count < MERGE_COUNT) return;

            int middleSlot = sameColorSlots[MERGE_COUNT / 2];
            Spool middle = spools[middleSlot];
            AudioManager.Sfx(AudioKeys.SPOOL_MERGE);

            foreach (int slot in sameColorSlots)
            {
                if (slot == middleSlot) continue;

                Spool other = spools[slot];
                Clear(other);
                landed.Remove(other);

                middle.TakeOver(other);
                onMerged(other, middle);
                other.MergeInto(GetPosition(middleSlot, 1));
            }

            middle.PlayUpgrade();
        }

        private int FindGap(int size)
        {
            int free = 0;

            for (int i = 0; i < spools.Length; i++)
            {
                free = spools[i] == null ? free + 1 : 0;
                if (free == size) return i - size + 1;
            }

            return -1;
        }

        private void ShiftLeft()
        {
            int next = 0;

            for (int i = 0; i < spools.Length; i++)
            {
                Spool spool = spools[i];
                if (spool == null) continue;

                spools[i] = null;
                spools[next++] = spool;
            }

            for (int i = 0; i < next; i += spools[i].Size)
                spools[i].ShiftTo(GetPosition(i, spools[i].Size));
        }

        private void Clear(Spool spool)
        {
            for (int i = 0; i < spools.Length; i++)
            {
                if (spools[i] != spool) continue;

                spools[i] = null;
                FreeSlots++;
            }
        }

        private Vector3 GetPosition(int slot, int size)
        {
            float x = (slots[slot].position.x + slots[slot + size - 1].position.x) * 0.5f;
            float z = size > 1 ? spoolZ + hugeOffset : spoolZ;
            return new Vector3(x, 0f, z);
        }

        private static void SetX(Transform target, float x)
        {
            Vector3 position = target.position;
            position.x = x;
            target.position = position;
        }
    }
}
