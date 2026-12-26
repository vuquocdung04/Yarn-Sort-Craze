using System;
using UnityEngine;

namespace YarnSortCraze
{
    public class BoosterController : MonoBehaviour
    {
        private const string REMOVE = "remove";
        private const string SHUFFLE = "shuffle";
        private const string MAGNET = "magnet";

        [SerializeField] private BoosterPicker picker;
        [SerializeField] private RectTransform toolLayer;
        [SerializeField] private SpoolTool reelPrefab;
        [SerializeField] private SpoolTool magnetPrefab;
        [SerializeField] private ShuffleTool shufflePrefab;

        private YarnPicture picture;
        private PictureKeys keys;
        private WaitArea waitArea;
        private SpoolQueue queue;
        private YarnPuller puller;
        private GamePlayConfigSO config;
        private Action<bool> setPaused;
        private BoosterButton[] buttons;
        private BoosterButton button;

        public bool CanCancel { get; set; } = true;
        public bool IsBusy { get; private set; }

        public void Init(Camera worldCamera, YarnPicture yarnPicture, PictureKeys pictureKeys, WaitArea area, SpoolQueue spoolQueue, YarnPuller yarnPuller,
            GamePlayConfigSO gamePlayConfig, BoosterButton[] boosterButtons, Action<bool> pause)
        {
            picture = yarnPicture;
            keys = pictureKeys;
            waitArea = area;
            queue = spoolQueue;
            puller = yarnPuller;
            config = gamePlayConfig;
            buttons = boosterButtons;
            setPaused = pause;
            picker.Init(worldCamera, config, EndPick);
            waitArea.Changed += RefreshButtons;
            queue.Changed += RefreshButtons;
            FillWaitArea();
            RefreshButtons();
        }

        private void OnDestroy()
        {
            if (waitArea != null) waitArea.Changed -= RefreshButtons;
            if (queue != null) queue.Changed -= RefreshButtons;
        }

        public bool CanUse(BoosterButton booster) => CanUse(booster.Entry.id);

        public void Use(BoosterButton booster)
        {
            if (!CanUse(booster))
            {
                AudioManager.Sfx(AudioKeys.SPOOL_BLOCKED);
                booster.Deny();
                return;
            }

            button = booster;

            switch (booster.Entry.id)
            {
                case REMOVE:
                    PickFromQueue();
                    break;
                case MAGNET:
                    PickFromWaitArea();
                    break;
                case SHUFFLE:
                    ShuffleAsync().Forget();
                    break;
            }
        }

        public bool TryFindExample(out Spool spool)
        {
            spool = button.Entry.id switch
            {
                REMOVE => queue.FindRemovable(),
                MAGNET => waitArea.FindBoostable(),
                _ => null
            };

            return spool != null;
        }

        private void FillWaitArea()
        {
            if (!Array.Exists(buttons, booster => booster.IsUnlockLevel && booster.Entry.id == MAGNET)) return;

            for (int i = 0; i < config.magnetIntroSpools; i++)
                if (queue.TryTakeWaiting(picture, out Spool spool)) waitArea.Place(spool);
        }

        private void RefreshButtons()
        {
            foreach (BoosterButton booster in buttons)
                if (booster.Entry != null) booster.SetUsable(CanUse(booster));
        }

        private bool CanUse(string id) => id switch
        {
            REMOVE => !waitArea.HasGuest && queue.HasRemovable,
            MAGNET => waitArea.HasBoostable,
            SHUFFLE => queue.CanShuffle,
            _ => false
        };

        private void PickFromQueue()
        {
            BeginPick(picture.GetPoint(picture.Width * 0.5f, picture.ClampToView(picture.Height) * 0.5f), TryRemove);

            foreach (Spool spool in waitArea.Spools)
                if (spool != null) picker.Dim(spool);

            foreach (QueueItem item in queue.Items)
                if (item.IsBlocked) picker.Dim(item);
        }

        private void PickFromWaitArea()
        {
            BeginPick(queue.Center, TryMagnet);

            foreach (Spool spool in waitArea.Spools)
                if (spool != null && !WaitArea.CanBoost(spool)) picker.Dim(spool);

            foreach (QueueItem item in queue.Items) picker.Dim(item);
        }

        private void BeginPick(Vector3 tipPoint, Action<Ray> tapped)
        {
            SetBusy(true);
            picker.Begin(button.Entry.descriptionKey, tipPoint, CanCancel, tapped);
            picker.Dim(keys);
        }

        private void EndPick()
        {
            picker.End();
            SetBusy(false);
        }

        private void SetBusy(bool busy)
        {
            IsBusy = busy;
            setPaused(busy);
        }

        private void TryRemove(Ray ray)
        {
            if (!queue.TryPick(ray, out QueueItem item)) return;

            if (item.IsBlocked)
            {
                item.Reject();
                return;
            }

            if (item is not Spool spool) return;

            Spend();
            queue.Take(spool);
            waitArea.ReceiveGuest(spool, config.removePoint, () => Pull(reelPrefab, spool));
        }

        private void TryMagnet(Ray ray)
        {
            if (!waitArea.TryPick(ray, out Spool spool)) return;

            if (!WaitArea.CanBoost(spool))
            {
                spool.Reject();
                ToastManager.Instance.ShowToast(LocalizationManager.Get(LocalizationKeys.TOAST_MAGNET_HUGE));
                return;
            }

            Spend();
            Pull(magnetPrefab, spool);
        }

        private void Spend()
        {
            EndPick();
            button.Spend();
            AudioManager.Sfx(AudioKeys.PICK_SPOOL);
        }

        private void Pull(SpoolTool prefab, Spool spool)
        {
            puller.Boost(spool, config.boosterSpeed);
            RefreshButtons();
            SimplePool2.Spawn(prefab, Vector3.zero, Quaternion.identity).Init(spool, toolLayer);
        }

        private async Awaitable ShuffleAsync()
        {
            SetBusy(true);
            button.Spend();
            AudioManager.Sfx(AudioKeys.MYSTERY_REVEAL);
            SimplePool2.Spawn(shufflePrefab, Vector3.zero, Quaternion.identity).Init(toolLayer, queue.Center, config.shuffleDuration);
            queue.Shuffle(picture);

            await Awaitable.WaitForSecondsAsync(config.shuffleDuration, destroyCancellationToken);

            queue.EndShuffle();
            SetBusy(false);
        }
    }
}
