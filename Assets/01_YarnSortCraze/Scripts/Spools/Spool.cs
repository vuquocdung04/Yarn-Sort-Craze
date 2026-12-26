using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace YarnSortCraze
{
    public class Spool : QueueItem
    {
        private const float WOBBLE_HOLD = 0.2f;
        private const float WOBBLE_FADE = 5f;
        private const int REJECT_SHAKES = 3;

        [SerializeField] private Transform model;
        [SerializeField] private Transform coil;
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
        private Vector3 coilScale;
        private Vector3 labelPosition;
        private Quaternion labelRotation;
        private Tween pulse;
        private Tween rejection;
        private SpoolCover cover;
        private Action onUncovered;
        private float wobbleHold;
        private float wobbleAmount;
        private float wobbleTime;
        private float wobblePitch;
        private float wobbleRoll;
        private float shakeRoll;
        private float squash;
        private int cells;
        private int collected;
        private int reserved;
        private int unitsPerCell;
        private int arrivingCells;
        private int mergeLevel;
        private int extraReach;
        private int coverLeft;
        private bool absorbed;
        private bool isOpen;
        private bool hidden;
        private bool opening;
        private bool boosted;

        public YarnColorEntry Color { get; private set; }
        public override int Size => size;
        public bool IsDone => collected >= cells;
        public int CellsLeft => cells - collected;
        public bool IsFilling => !IsDone && !absorbed;
        public bool IsBoosted => boosted;
        public bool IsMerging => arrivingCells > 0;
        public bool NeedsReach => boosted && CellsLeft > reserved;
        public bool CanShuffle => size == 1 && !IsCovered && (cover == null || cover.IsOpened);
        public float PullSpeed { get; private set; } = 1f;
        public int Reach => Mathf.Max(config.reachRows, extraReach);
        public Transform Core => core;
        public bool IsCovered { get; private set; }
        public override bool IsBlocked => IsCovered;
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
            coilScale = coil.localScale;
            labelRotation = label.transform.localRotation;
            materials[1] = bodies[0].sharedMaterials[1];

            SetOpen(false);
            SetOutline(false);
            RefreshCount();
        }

        public void Hide()
        {
            hidden = true;
            label.gameObject.SetActive(false);
            SetOutline(false);
        }

        public void AddCover(SpoolCover prefab, int count, Action uncovered)
        {
            onUncovered = uncovered;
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
            onUncovered();
        }

        protected override void PlayReject()
        {
            if (IsCovered) ShakeCover();
            else if (isOpen || !opening) ShakeBody();
        }

        private void ShakeCover()
        {
            cover.Shake();
            model.DOKill(true);
            model.DOPunchRotation(new Vector3(0f, 0f, config.coverShakeAngle), config.coverShakeDuration, 8, 0.5f).SetLink(gameObject);
        }

        private void ShakeBody()
        {
            rejection.Kill(true);
            rejection = DOTween.Sequence().SetLink(gameObject)
                .Append(SquashTo(config.rejectSquash, config.pressDuration).SetEase(Ease.OutQuad))
                .Append(SquashTo(0f, config.rejectDuration - config.pressDuration).SetEase(Ease.OutBack))
                .Insert(0f, DOVirtual.Float(0f, 1f, config.rejectDuration, SetShake).SetEase(Ease.Linear));
        }

        public void Open(bool animate)
        {
            if (isOpen || opening) return;

            rejection.Kill(true);
            if (hidden && animate) PlayReveal();
            else if (cover != null && !cover.IsOpened) opening = true;
            else OpenBody(animate);
        }

        private void PlayReveal()
        {
            opening = true;
            AudioManager.Sfx(AudioKeys.MYSTERY_REVEAL);
            Vector3 press = Vector3.Scale(modelScale, new Vector3(1.15f, 0.5f, 1.15f));

            DOTween.Sequence().SetTarget(this).SetLink(gameObject)
                .AppendInterval(config.revealDelay)
                .Append(model.DOLocalRotate(new Vector3(0f, config.revealSpin, 0f), config.revealDuration, RotateMode.FastBeyond360).SetEase(Ease.InQuad))
                .Join(model.DOScale(press, config.revealDuration).SetEase(Ease.InCubic))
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
            StopMotion();
            ReleaseCover();
            if (!isOpen) OpenBody(true);
            SetOutline(false);
            PlayTapFx();

            Vector3 start = transform.position;
            float rise = config.jumpDuration * 0.3f;
            float fall = config.jumpDuration - rise;

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(SquashTo(config.pressSquash, config.pressDuration).SetEase(Ease.OutQuad))
                .Append(DOVirtual.Float(0f, 1f, config.jumpDuration, progress => Fly(start, position, progress)).SetEase(Ease.Linear))
                .Insert(config.pressDuration, SquashTo(-config.jumpStretch, rise).SetEase(Ease.OutQuad))
                .Insert(config.pressDuration + rise, SquashTo(0f, fall).SetEase(Ease.InOutSine))
                .Insert(config.pressDuration + rise, transform.DOScale(WaitScale, fall).SetEase(Ease.InOutSine))
                .AppendCallback(() => onLanded())
                .Append(SquashTo(config.landSquash, config.landDuration * 0.25f).SetEase(Ease.OutQuad))
                .Append(SquashTo(0f, config.landDuration * 0.75f).SetEase(Ease.OutBack, 3f));
        }

        public void PlaceInWaitArea(Vector3 position)
        {
            if (!isOpen) OpenBody(false);
            SetOutline(false);
            transform.position = position;
            transform.localScale = Vector3.one * WaitScale;
        }

        public void PlayTapFx()
        {
            ParticleFx fx = SimplePool2.Spawn(config.tapFx, transform.position, Quaternion.identity);
            fx.transform.localScale = transform.localScale * size;

            foreach (ParticleSystem particle in fx.ListParticle)
            {
                ParticleSystem.MainModule main = particle.main;
                main.startColor = Color.color;
            }

            fx.PlayPooled();
        }

        public void ShiftTo(Vector3 position)
        {
            this.DOKill();
            transform.DOMove(position, config.shiftDuration).SetEase(Ease.OutQuad).SetTarget(this).SetLink(gameObject);
        }

        public void Swirl(Vector3 position, Vector3 center)
        {
            rejection.Kill(true);
            Close();
            transform.DOKill();
            QueuePosition = position;

            Vector3 from = transform.localPosition - center;
            Vector3 to = position - center;
            float height = config.shuffleHeight * UnityEngine.Random.Range(0.6f, 1f);

            DOVirtual.Float(0f, 1f, config.shuffleDuration, progress => transform.localPosition = center + GetSwirlOffset(from, to, height, progress))
                .SetEase(Ease.Linear).SetTarget(transform).SetLink(gameObject);
        }

        public void Boost(float speed)
        {
            boosted = true;
            PullSpeed = Mathf.Max(PullSpeed, speed);
        }

        public void ExtendReach(int rows) => extraReach = Mathf.Max(extraReach, rows);

        public int Reserve(int wanted)
        {
            int granted = Mathf.Min(wanted, CellsLeft - reserved);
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
            arrivingCells += other.CellsLeft;
            mergeLevel = Mathf.Max(mergeLevel, other.mergeLevel);
            ExtendReach(other.extraReach);
            if (other.boosted) Boost(other.PullSpeed);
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
            StopMotion();

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(transform.DOJump(position, config.mergeHeight, 1, config.mergeDuration).SetEase(Ease.InSine))
                .Join(transform.DOScale(config.waitScale * 0.6f, config.mergeDuration).SetEase(Ease.InQuad))
                .OnComplete(() => gameObject.SetActive(false));
        }

        public void Finish()
        {
            AudioManager.Sfx(AudioKeys.SPOOL_DONE);
            label.gameObject.SetActive(false);
            StopMotion();

            float amount = wobbleAmount;
            Vector3 scale = Vector3.one * (mergeLevel > 0 ? config.mergedScale : WaitScale);
            Vector3 press = Vector3.Scale(scale, new Vector3(1.12f, 0.82f, 1.12f));
            Vector3 stretch = Vector3.Scale(scale, new Vector3(0.9f, 1.15f, 0.9f));

            DOTween.Sequence().SetTarget(transform).SetLink(gameObject)
                .Append(transform.DOScale(press, config.finishDelay).SetEase(Ease.OutQuad))
                .Join(DOVirtual.Float(amount, 0f, config.finishDelay, SetWobble))
                .Append(transform.DOMoveY(transform.position.y + config.finishHeight, config.finishDuration).SetEase(Ease.OutCubic))
                .Join(transform.DOScale(stretch, config.finishDuration * 0.5f).SetEase(Ease.OutQuad))
                .AppendCallback(PlayFinishFx)
                .Append(transform.DOScale(0f, 0.1f).SetEase(Ease.InQuad))
                .OnComplete(() => gameObject.SetActive(false));
        }

        private Vector3 GetSwirlOffset(Vector3 from, Vector3 to, float height, float progress)
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            float lift = Mathf.Sin(progress * Mathf.PI);
            Vector3 offset = Vector3.Lerp(from, to, eased);
            offset = Vector3.Lerp(offset, Vector3.ClampMagnitude(offset, config.shuffleRadius), lift);
            return Quaternion.Euler(0f, 360f * config.shuffleTurns * eased, 0f) * offset + Vector3.up * (height * lift);
        }

        private void Fly(Vector3 start, Vector3 end, float progress)
        {
            float lift = Mathf.Sin(progress * Mathf.PI);
            Vector3 lean = Vector3.Cross(Vector3.up, end - start);
            transform.position = Vector3.Lerp(start, end, progress) + Vector3.up * (config.jumpHeight * lift);
            transform.localRotation = Quaternion.AngleAxis(config.jumpTilt * lift, lean);
        }

        private void StopMotion()
        {
            rejection.Kill(true);
            this.DOKill();
            transform.DOKill();
            SetSquash(0f);
        }

        private Tween SquashTo(float amount, float duration) => DOTween.To(() => squash, SetSquash, amount, duration);

        private void SetSquash(float amount)
        {
            squash = amount;
            float wide = 1f + squash * 0.6f;
            coil.localScale = Vector3.Scale(coilScale, new Vector3(wide, 1f - squash, wide));
            RefreshPose();
        }

        private void Close()
        {
            if (!isOpen && !opening) return;

            this.DOKill();
            model.DOKill();
            model.localRotation = Quaternion.identity;
            model.localScale = modelScale;
            opening = false;
            SetOpen(false);
            SetOutline(false);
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
            wobbleRoll = Mathf.Sin(phase) * config.wobbleAngle * amount;
            wobblePitch = Mathf.Cos(phase) * config.wobbleAngle * 0.4f * amount;
            RefreshPose();
        }

        private void SetShake(float progress)
        {
            shakeRoll = Mathf.Sin(progress * REJECT_SHAKES * Mathf.PI * 2f) * (1f - progress) * config.rejectAngle / size;
            RefreshPose();
        }

        private void RefreshPose()
        {
            float roll = wobbleRoll + shakeRoll;
            Quaternion tilt = Quaternion.Euler(wobblePitch, 0f, roll);
            model.localRotation = tilt;

            Vector3 pivot = model.localPosition;
            Vector3 offset = labelPosition - pivot;
            offset.y *= 1f - squash;
            label.transform.localPosition = pivot + tilt * offset;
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

            rejection.Kill(true);
            transform.DOKill();
            SetSquash(0f);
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
