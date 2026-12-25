using System;
using System.Collections.Generic;
using UnityEngine;

namespace YarnSortCraze
{
    public class WaitArea : MonoBehaviour
    {
        private const int MERGE_COUNT = 3;

        [SerializeField] private Transform[] slots;
        [SerializeField] private Transform addSlot;
        [SerializeField] private SlotWarning warning;
        [SerializeField] private float spoolZ = -1.95f;

        private readonly List<Spool> landed = new();
        private readonly List<int> sameColorSlots = new();
        private Spool[] spools;
        private Action<Spool, Spool> onMerged;
        private float hugeOffset;

        public int FreeSlots { get; private set; }

        public bool IsSettled
        {
            get
            {
                foreach (Spool spool in spools)
                    if (spool != null && !landed.Contains(spool)) return false;

                return true;
            }
        }

        public void Init(LevelData level, GamePlayConfigSO config, Action<Spool, Spool> merged)
        {
            onMerged = merged;
            hugeOffset = config.hugeWaitOffset;
            warning.Init(config);

            int count = Mathf.Min(level.slots, slots.Length);
            spools = new Spool[count];
            FreeSlots = count;

            float spacing = slots[1].position.x - slots[0].position.x;
            float left = -spacing * (count + (level.hasAddSlot ? 1 : 0) - 1) * 0.5f;

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].gameObject.SetActive(i < count);
                SetX(slots[i], left + spacing * i);
            }

            addSlot.gameObject.SetActive(level.hasAddSlot);
            SetX(addSlot, left + spacing * count);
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

        public void Receive(Spool spool, int slot)
        {
            for (int i = 0; i < spool.Size; i++) spools[slot + i] = spool;
            FreeSlots -= spool.Size;
            spool.JumpTo(GetPosition(slot, spool.Size), () => OnLanded(spool));
            RefreshWarning();
        }

        public bool HasColor(YarnColorEntry color)
        {
            foreach (Spool spool in landed)
                if (spool.Color == color) return true;

            return false;
        }

        public int Reserve(YarnColorEntry color, int wanted, out Spool spool)
        {
            foreach (Spool candidate in landed)
            {
                if (candidate.Color != color) continue;

                int granted = candidate.Reserve(wanted);
                if (granted == 0) continue;

                spool = candidate;
                return granted;
            }

            spool = null;
            return 0;
        }

        public void Release(Spool spool)
        {
            landed.Remove(spool);
            Clear(spool);
            spool.Finish();
            RefreshWarning();
        }

        private void OnLanded(Spool spool)
        {
            landed.Add(spool);
            TryMerge(spool.Color);
            RefreshWarning();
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
