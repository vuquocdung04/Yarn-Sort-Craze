using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class SpoolIce : SpoolCover
    {
        private const float FULL_CRACK = 1.05f;

        private static readonly int RevealId = Shader.PropertyToID("_Reveal");
        private static readonly int GlowId = Shader.PropertyToID("_Glow");
        private static readonly int CrackFlipId = Shader.PropertyToID("_CrackFlip");
        private static readonly int AgeId = Shader.PropertyToID("_Age");

        [SerializeField] private GameObject block;
        [SerializeField] private Renderer shell;
        [SerializeField] private Renderer shards;

        private MaterialPropertyBlock shellBlock;
        private MaterialPropertyBlock shardsBlock;
        private Vector4 crackFlip;
        private float crack;
        private float glow;

        protected override void Setup()
        {
            shellBlock = new MaterialPropertyBlock();
            shardsBlock = new MaterialPropertyBlock();
            crackFlip = new Vector4(RandomSign(), RandomSign());
            shards.enabled = false;
            RefreshShell();
        }

        protected override Sequence PlayCount(float progress)
        {
            return DOTween.Sequence()
                .Append(DOVirtual.Float(crack, progress, Config.iceCrackDuration, SetCrack).SetEase(Ease.OutCubic))
                .Join(DOVirtual.Float(Config.iceCrackGlow, 0f, Config.iceCrackDuration, SetGlow).SetEase(Ease.OutQuad))
                .Join(transform.DOPunchScale(BaseScale * Config.iceCrackPunch, Config.iceCrackDuration, 1, 0f));
        }

        protected override Sequence PlayOpen()
        {
            return DOTween.Sequence()
                .Append(DOVirtual.Float(crack, FULL_CRACK, Config.iceBreakDelay, SetCrack))
                .Join(DOVirtual.Float(0f, 1f, Config.iceBreakDelay, SetGlow))
                .Join(transform.DOScale(BaseScale * (1f + Config.iceCrackPunch), Config.iceBreakDelay).SetEase(Ease.OutQuad))
                .AppendCallback(Shatter)
                .Append(DOVirtual.Float(0f, Config.iceShardDuration, Config.iceShardDuration, SetAge).SetEase(Ease.Linear));
        }

        private void Shatter()
        {
            block.SetActive(false);
            shards.enabled = true;
            SetAge(0f);

            AudioManager.Sfx(AudioKeys.ICE_BREAK);
            SimplePool2.Spawn(Config.iceBreakFx, transform.position, transform.rotation).PlayPooled();
            NotifyOpened();
        }

        private static int RandomSign() => Random.value < 0.5f ? -1 : 1;

        private void SetCrack(float value)
        {
            crack = value;
            RefreshShell();
        }

        private void SetGlow(float value)
        {
            glow = value;
            RefreshShell();
        }

        private void SetAge(float age)
        {
            shardsBlock.SetFloat(AgeId, age);
            shards.SetPropertyBlock(shardsBlock);
        }

        private void RefreshShell()
        {
            shellBlock.SetVector(CrackFlipId, crackFlip);
            shellBlock.SetFloat(RevealId, crack);
            shellBlock.SetFloat(GlowId, glow);
            shell.SetPropertyBlock(shellBlock);
        }
    }
}
