using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace YarnSortCraze
{
    public class SpoolTapInput : MonoBehaviour
    {
        private readonly List<RaycastResult> uiHits = new();
        private Camera worldCamera;
        private SpoolQueue queue;
        private WaitArea waitArea;
        private Action<Spool> onTaken;
        private PointerEventData pointerData;

        public bool Locked { get; set; }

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

            if (!queue.TryPick(worldCamera.ScreenPointToRay(position), out Spool spool)) return;

            if (spool.IsBlocked)
            {
                spool.ShakeBlocker();
                return;
            }

            if (!waitArea.TryGetFreeSlot(spool.Size, out int slot)) return;

            queue.Take(spool);
            waitArea.Receive(spool, slot);
            onTaken(spool);
        }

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
