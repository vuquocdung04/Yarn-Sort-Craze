using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace YarnSortCraze
{
    public class Spool : MonoBehaviour
    {
        private const float WOBBLE_HOLD = 0.2f;
        private const float WOBBLE_FADE = 5f;

        [SerializeField] private Transform model;
        [SerializeField] private GameObject closedBody;
        [SerializeField] private GameObject openBody;
        [SerializeField] private GameObject standardBody;
        [SerializeField] private GameObject[] mergedBodies;
        [SerializeField] private Transform core;
        [SerializeField] private GameObject[] rings;
        [SerializeField] private Renderer[] bodies;
        [SerializeField] private TextMeshPro label;
        [SerializeField] private Material mysteryMaterial;
        [SerializeField] private int size = 1;
        [SerializeField] private float closedLabelY = 1.076f;
        [SerializeField] private float openLabelY = 2.026f;

        private readonly Material[] materials = new Material[2];
        private GamePlayConfigSO config;
        private Vector3 modelScale;
        private Vector3 labelPosition;
        private Quaternion labelRotation;
        private Tween pulse;
        private SpoolLock padlock;
        private SpoolCover cover;
        private float wobbleHold;
        private float wobbleAmount;
        private float wobbleTime;
        private int cells;
        private int collected;
        private int reserved;
        private int unitsPerCell;
        private int arrivingCells;
        private int mergeLevel;
        private int coverLeft;
        private bool absorbed;
        private bool isOpen;
        private bool hidden;
        private bool opening;

        public YarnColorEntry Color { get; private set; }
        public int Size => size;
        public bool IsDone => collected >= cells;
        public Transform Core => core;
        public Transform KeySlot => padlock.KeySlot;
        public bool IsLocked { get; private set; }
        public bool IsCovered { get; private set; }
        public bool IsBlocked => IsLocked || IsCovered;
        public bool NeedsKey { get; private set; }
        private float WaitScale => size > 1 ? config.hugeWaitScale : config.waitScale;

        public void Init(YarnColorEntry color, int count, int levelUnitsPerCell, GamePlayConfigSO gamePlayConfig)
        {
            Color = color;
            config = gamePlayConfig;
            unitsPerCell = Mathf.Max(1, levelUnitsPerCell);
            cells = count / unitsPerCell;
            collected = 0;
            reserved = 0;
            modelScale = model.localScale;
            labelRotation = label.transform.localRotation;
            materials[1] = bodies[0].sharedMaterials[1];

            SetOpen(false);
            SetOutline(false);
            RefreshCount();
        }

        public void AddLock(SpoolLock prefab)
        {
            padlock = Instantiate(prefab, transform);
            padlock.Init(config);
            IsLocked = true;
            NeedsKey = true;
        }

        public void Hide()
        {
            hidden = true;
            label.gameObject.SetActive(false);
            SetOutline(false);
        }

        public void AddCover(SpoolCover prefab, int count)
        {
            cover = Instantiate(prefab, transform);
            cover.Init(count, config);
            coverLeft = count;
            IsCovered = true;
            label.gameObject.SetActive(false);
            model.gameObject.SetActive(!cover.HidesSpool);
        }

        public void CountCover()
        {
            if (!IsCovered) return;

            coverLeft--;
            if (coverLeft > 0)
            {
                cover.CountDown(coverLeft);
                return;
            }

            IsCovered = false;
            model.gameObject.SetActive(true);
            cover.Open(OnCoverOpened);
        }

        private void OnCoverOpened()
        {
            label.gameObject.SetActive(true);
            if (opening && !isOpen) OpenBody(true);
        }

        public void ShakeBlocker()
        {
            if (IsLocked)
            {
                padlock.Shake();
                return;
            }

            cover.Shake();
            model.DOKill(true);
            model.DOPunchRotation(new Vector3(0f, 0f, config.coverShakeAngle), config.coverShakeDuration, 8, 0.5f).SetLink(gameObject);
        }

        public void ClaimKey() => NeedsKey = false;

        public void HitLock() => padlock.Hit();

        public void Unlock(Action onUnlocked)
        {
            padlock.Open(() =>
            {
                IsLocked = false;
                onUnlocked();
            });
        }

        public void MoveInQueue(Vector3 position)
        {
            transform.DOKill();
            transform.DOLocalMove(position, config.advanceDuration).SetEase(Ease.OutQuad).SetLink(gameObject);
        }

        public void Open(bool animate)
        {
            if (isOpen || opening) return;

            if (hidden && animate) PlayReveal();
            else if (cover != null && !cover.IsOpened) opening = true;
            else OpenBody(animate);
        }

        private void PlayReveal()
        {
            opening = true;
            Vector3 squash = Vector3.Scale(modelScale, new Vector3(1.15f, 0.5f, 1.15f));

            DOTween.Sequence().SetTarget(this).SetLink(gameObject)
                .AppendInterval(config.revealDelay)
                .Append(model.DOLocalRotate(new Vector3(0f, config.revealSpin, 0f), config.revealDuration, RotateMode.FastBeyond360).SetEase(Ease.InQuad))
                .Join(model.DOScale(squash, config.revealDuration).SetEase(Ease.InCubic))
                .AppendCallback(() => OpenBody(true));
        }

        private void OpenBody(bool animate)
        {
            if (hidden)
            {
                hidden = false;
                label.gameObject.SetActive(true);
            }

            SetOpen(true);
            SetOutline(true);
            if (!animate) return;

            model.DOKill();
            model.localRotation = Quaternion.identity;
            model.localScale = new Vector3(modelScale.x, modelScale.y * 0.4f, modelScale.z);
            model.DOScale(modelScale, config.openDuration).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        public void JumpTo(Vector3 position, Action onLanded)
        {
            this.DOKill();
            transform.DOKill();
            ReleaseCover();
            if (!isOpen) OpenBody(true);
            SetOutline(false);

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(transform.DOJump(position, config.jumpHeight, 1, config.jumpDuration).SetEase(Ease.InOutSine))
                .Join(transform.DOScale(WaitScale, config.jumpDuration).SetEase(Ease.InOutSine))
                .AppendCallback(() => onLanded())
                .Append(transform.DOPunchScale(new Vector3(0.12f, -0.14f, 0.12f), 0.25f, 4, 0.6f));
        }

        public void ShiftTo(Vector3 position)
        {
            this.DOKill();
            transform.DOMove(position, config.shiftDuration).SetEase(Ease.OutQuad).SetTarget(this).SetLink(gameObject);
        }

        public int Reserve(int wanted)
        {
            int granted = Mathf.Min(wanted, cells - collected - reserved);
            reserved += granted;
            return granted;
        }

        public void Collect()
        {
            reserved--;
            collected++;
            RefreshCount();
            Pulse();
            wobbleHold = WOBBLE_HOLD;
        }

        public void Tick(float deltaTime)
        {
            wobbleHold -= deltaTime;
            float target = wobbleHold > 0f ? 1f : 0f;
            if (wobbleAmount == 0f && target == 0f) return;

            wobbleAmount = Mathf.MoveTowards(wobbleAmount, target, deltaTime * WOBBLE_FADE);
            wobbleTime = wobbleAmount > 0f ? wobbleTime + deltaTime : 0f;
            SetWobble(wobbleAmount);
        }

        public void TakeOver(Spool other)
        {
            cells += other.cells;
            collected += other.collected;
            reserved += other.reserved;
            arrivingCells += other.cells - other.collected;
            mergeLevel = Mathf.Max(mergeLevel, other.mergeLevel);
        }

        public void PlayUpgrade()
        {
            mergeLevel++;
            DOVirtual.DelayedCall(config.mergeDuration, ShowUpgrade, false).SetLink(gameObject);
        }

        public void MergeInto(Vector3 position)
        {
            absorbed = true;
            label.gameObject.SetActive(false);
            this.DOKill();
            transform.DOKill();

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(transform.DOJump(position, config.mergeHeight, 1, config.mergeDuration).SetEase(Ease.InSine))
                .Join(transform.DOScale(config.waitScale * 0.6f, config.mergeDuration).SetEase(Ease.InQuad))
                .OnComplete(() => gameObject.SetActive(false));
        }

        public void Finish()
        {
            label.gameObject.SetActive(false);
            this.DOKill();
            transform.DOKill();

            float amount = wobbleAmount;
            Vector3 scale = Vector3.one * (mergeLevel > 0 ? config.mergedScale : WaitScale);
            Vector3 squash = Vector3.Scale(scale, new Vector3(1.12f, 0.82f, 1.12f));
            Vector3 stretch = Vector3.Scale(scale, new Vector3(0.9f, 1.15f, 0.9f));

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(transform.DOScale(squash, config.finishDelay).SetEase(Ease.OutQuad))
                .Join(DOVirtual.Float(amount, 0f, config.finishDelay, SetWobble))
                .Append(transform.DOMoveY(transform.position.y + config.finishHeight, config.finishDuration).SetEase(Ease.OutCubic))
                .Join(transform.DOScale(stretch, config.finishDuration * 0.5f).SetEase(Ease.OutQuad))
                .AppendCallback(PlayFinishFx)
                .Append(transform.DOScale(0f, 0.1f).SetEase(Ease.InQuad))
                .OnComplete(() => gameObject.SetActive(false));
        }

        private void ReleaseCover()
        {
            if (cover == null) return;

            cover.Release();
            cover = null;
        }

        private void PlayFinishFx()
        {
            if (config.finishFx == null) return;

            Quaternion rotation = labelRotation * config.finishFx.transform.localRotation;
            SimplePool2.Spawn(config.finishFx, core.position, rotation).PlayPooled();
        }

        private void SetWobble(float amount)
        {
            float phase = wobbleTime * config.wobblePerSecond * Mathf.PI * 2f;
            float roll = Mathf.Sin(phase) * config.wobbleAngle * amount;
            float pitch = Mathf.Cos(phase) * config.wobbleAngle * 0.4f * amount;

            Quaternion tilt = Quaternion.Euler(pitch, 0f, roll);
            model.localRotation = tilt;

            Vector3 pivot = model.localPosition;
            label.transform.localPosition = pivot + tilt * (labelPosition - pivot);
            label.transform.localRotation = labelRotation * Quaternion.Euler(0f, 0f, roll);
        }

        private void Pulse()
        {
            if (pulse.IsActive()) return;

            model.DOKill();
            model.localScale = modelScale;
            Vector3 punch = new(modelScale.x * config.spoolPulse, -modelScale.y * config.spoolPulse, modelScale.z * config.spoolPulse);
            pulse = model.DOPunchScale(punch, config.spoolPulseDuration, 1, 0f).SetLink(gameObject);
        }

        private void ShowUpgrade()
        {
            if (absorbed || IsDone) return;

            arrivingCells = 0;
            RefreshCount();

            standardBody.SetActive(false);
            int body = Mathf.Min(mergeLevel, mergedBodies.Length) - 1;
            for (int i = 0; i < mergedBodies.Length; i++) mergedBodies[i].SetActive(i == body);

            transform.DOKill();
            transform.localScale = Vector3.one * (config.waitScale * 0.85f);
            transform.DOScale(config.mergedScale, 0.35f).SetEase(Ease.OutBack, 2.5f).SetLink(gameObject);
        }

        private void SetOpen(bool open)
        {
            isOpen = open;
            closedBody.SetActive(!open);
            openBody.SetActive(open);

            Vector3 position = label.transform.localPosition;
            position.y = open ? openLabelY : closedLabelY;
            label.transform.localPosition = position;
            labelPosition = position;
        }

        private void SetOutline(bool outline)
        {
            materials[0] = hidden ? mysteryMaterial : outline ? Color.outlineMaterial : Color.material;
            foreach (Renderer body in bodies) body.sharedMaterials = materials;
        }

        private void RefreshCount()
        {
            label.SetText("{0}", Mathf.Max(0, cells - collected - arrivingCells) * unitsPerCell);

            float filled = (float)collected / cells * rings.Length;
            for (int i = 0; i < rings.Length; i++)
            {
                bool show = filled >= i + 0.5f;
                if (rings[i].activeSelf != show) rings[i].SetActive(show);
            }
        }
    }
}
