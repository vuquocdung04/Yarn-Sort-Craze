using System;
using System.Collections.Generic;
using RDG;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace YarnSortCraze
{
    public class SpoolTapInput : MonoBehaviour
    {
        private const long PICK_VIBRATION = 25;

        private readonly List<RaycastResult> uiHits = new();
        private Camera worldCamera;
        private SpoolQueue queue;
        private WaitArea waitArea;
        private Action<Spool> onTaken;
        private PointerEventData pointerData;

        public bool Locked { get; set; }
        public Func<Spool, bool> Filter { get; set; }

        public void Init(Camera gameCamera, SpoolQueue spoolQueue, WaitArea area, Action<Spool> taken)
        {
            worldCamera = gameCamera;
            queue = spoolQueue;
            waitArea = area;
            onTaken = taken;
        }

        private void Update()
        {
            if (worldCamera == null || Locked) return;

            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;

            Vector2 position = pointer.position.ReadValue();
            if (IsOverUI(position)) return;

            if (!queue.TryPick(worldCamera.ScreenPointToRay(position), out QueueItem item)) return;

            if (item is not Spool spool || !IsAllowed(spool) || !queue.CanTake(spool) || !waitArea.TryGetFreeSlot(spool.Size, out int slot))
            {
                item.Reject();
                return;
            }

            AudioManager.Sfx(AudioKeys.PICK_SPOOL);
            Vibration.Vibrate(PICK_VIBRATION);
            queue.Take(spool);
            waitArea.Receive(spool, slot);
            onTaken(spool);
        }

        private bool IsAllowed(Spool spool) => Filter == null || Filter(spool);

        private bool IsOverUI(Vector2 position)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            pointerData ??= new PointerEventData(eventSystem);
            pointerData.position = position;
            uiHits.Clear();
            eventSystem.RaycastAll(pointerData, uiHits);
            return uiHits.Count > 0;
        }
    }
}
