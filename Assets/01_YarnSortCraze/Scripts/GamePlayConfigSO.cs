using System;
using UnityEngine;

namespace YarnSortCraze
{
    [Serializable]
    public struct StreakEntry
    {
        [Min(1)] public int step;
        [Min(1)] public int multiplier;
    }

    [CreateAssetMenu(menuName = "Yarn Sort Craze/GamePlay/GamePlay Config", fileName = "GamePlayConfigSO")]
    public class GamePlayConfigSO : ScriptableObject
    {
        [Header("Queue")]
        public float columnSpacing = 1.971f;
        public float rowSpacing = 1.86f;
        public float frontZ = -4.38f;
        public float advanceDuration = 0.25f;
        public float openDuration = 0.3f;

        [Header("Jump To Wait Area")]
        public float jumpHeight = 2.5f;
        public float jumpDuration = 0.4f;
        public float waitScale = 0.74f;
        public float hugeWaitScale = 0.84f;
        public float hugeWaitOffset = 0.44f;
        public float shiftDuration = 0.2f;

        [Header("Lock And Key")]
        public float keyLength = 15f;
        [Min(1)] public int keyColumns = 7;
        public float keyTilt = 18f;
        public float keySwayAngle = 6f;
        public float keySwayDuration = 0.8f;
        public float keySinkSpeed = 22f;
        public float keyPopScale = 1.25f;
        public float keyPopDuration = 0.18f;
        public float keyFallDuration = 0.6f;
        public float keyFallArc = 1.4f;
        public float keyInsertDuration = 0.1f;
        public float keyTurnDuration = 0.15f;
        public float unlockDuration = 0.233f;
        public float lockHitPunch = 0.14f;
        public Vector3 lockBreakOffset = new(1.1f, 0f, -1.6f);
        public float lockBreakHeight = 1.8f;
        public float lockBreakAngle = -110f;
        public float lockBreakDuration = 0.5f;
        public float lockShakeAngle = 14f;
        public float lockShakeDuration = 0.35f;

        [Header("Mystery Spool")]
        public float revealDelay = 0.18f;
        public float revealDuration = 0.26f;
        public float revealSpin = 360f;

        [Header("Covered Spool")]
        public float coverNumberPunch = 0.4f;
        public float coverNumberDuration = 0.32f;
        public float coverShakeAngle = 7f;
        public float coverShakeDuration = 0.35f;

        [Header("Ice Spool")]
        public float iceCrackDuration = 0.32f;
        [Range(0f, 1f)] public float iceCrackGlow = 0.6f;
        public float iceCrackPunch = 0.07f;
        public float iceBreakDelay = 0.08f;
        public float iceShardDuration = 0.45f;
        public ParticleFx iceBreakFx;

        [Header("Box Spool")]
        public float boxHopAngle = 11f;
        public float boxHopDuration = 0.34f;
        public float boxHopPunch = 0.08f;
        public float boxOpenDelay = 0.08f;
        public float boxOpenAngle = 95f;
        public float boxOpenDuration = 0.3f;
        public float boxLinger = 0.04f;
        public float boxLeaveDuration = 0.18f;
        public ParticleFx boxOpenFx;

        [Header("Last Slot Warning")]
        public float warningFadeDuration = 0.2f;
        public float warningPulseDuration = 0.55f;
        [Range(0f, 1f)] public float warningMinAlpha = 0.45f;

        [Header("Merge")]
        public float mergeHeight = 1.4f;
        public float mergeDuration = 0.32f;
        public float mergedScale = 0.92f;

        [Header("Pull Yarn")]
        [Min(1)] public int reachRows = 6;
        public float cellsPerSecond = 14f;
        [Range(0f, 0.5f)] public float speedVariation = 0.15f;
        public float startStagger = 0.25f;
        public float speedUpDuration = 0.35f;
        public float threadReachDuration = 0.26f;
        public float threadReleaseDuration = 0.3f;

        [Header("Thread")]
        public float threadWidth = 0.076f;
        public float threadWave = 0.17f;
        public float threadWaveSpeed = 5f;
        public float threadWaveCount = 1.3f;
        [Range(0f, 1f)] public float threadCurl = 0.7f;
        public float threadFlow = 0.11f;
        public float threadLooseRows = 2f;
        [Range(0f, 1f)] public float threadGather = 0.3f;
        public float threadBundleWidth = 0.4f;
        public float threadSpring = 120f;
        public float threadDamping = 9f;
        public float threadKick = 0.35f;
        public float threadBackDepth = 2f;
        public float threadHugeDepth = 1f;
        public Vector2 threadShadowOffset = new(0.04f, -0.07f);

        [Header("Spool Reaction")]
        public float spoolPulse = 0.06f;
        public float spoolPulseDuration = 0.16f;
        public float wobbleAngle = 8f;
        public float wobblePerSecond = 3f;

        [Header("Spool Done")]
        public float finishDelay = 0.12f;
        public float finishHeight = 2.2f;
        public float finishDuration = 0.32f;
        public ParticleFx finishFx;

        [Header("Score")]
        public int scorePerCell = 74;
        public float scoreInterval = 0.34f;
        public float scoreDenseInterval = 0.23f;
        public float scoreLightRate = 80f;
        public float scoreFullRate = 320f;
        public Vector2 scoreSpread = new(0.1f, 0.06f);
        public float scoreGather = 0.14f;
        public float scoreHold = 0.025f;
        public float scoreDrift = 0.08f;
        public float scoreFlight = 0.24f;
        public float scoreFlightScale = 0.8f;
        public float scoreCountDuration = 0.2f;
        public float scoreStarPop = 0.28f;
        public float scoreStarPunch = 0.22f;
        public Gradient scoreColor = new();
        public Gradient scoreHighlight = new();

        [Header("Result")]
        public int winCoin = 25;
        public int winAdMultiplier = 2;
        public float winDelay = 0.9f;
        public float resultDelay = 1.5f;

        [Header("Win Streak")]
        public StreakEntry[] streakEntries =
        {
            new() { step = 3, multiplier = 2 },
            new() { step = 6, multiplier = 3 }
        };

        public int StreakLength => streakEntries[^1].step;

        public int NextStreak(int step) => step < StreakLength ? step + 1 : 1;

        public int CountStreakReached(int step)
        {
            int count = 0;
            while (count < streakEntries.Length && streakEntries[count].step <= step) count++;
            return count;
        }

        public int StreakMultiplier(int step)
        {
            int reached = CountStreakReached(step);
            return reached > 0 ? streakEntries[reached - 1].multiplier : 1;
        }
    }
}
