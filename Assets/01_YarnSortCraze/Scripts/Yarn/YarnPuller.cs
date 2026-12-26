using System;
using UnityEngine;

namespace YarnSortCraze
{
    public class YarnPuller : MonoBehaviour
    {
        private struct Pull
        {
            public Spool Spool;
            public YarnThreads.Thread Thread;
            public int Row;
            public int Cells;
            public float Delay;
            public float Speed;
            public float Progress;
            public float Time;
        }

        private YarnPicture picture;
        private YarnThreads threads;
        private WaitArea waitArea;
        private SpoolQueue queue;
        private PictureKeys keys;
        private GamePlayConfigSO config;
        private Action<int> onPulled;
        private Action onCleared;
        private Action onStuck;
        private Pull[] pulls;
        private int cellsLeft;
        private bool running;

        public bool Paused { get; set; }

        public void Init(YarnPicture yarnPicture, YarnThreads yarnThreads, WaitArea area, SpoolQueue spoolQueue, PictureKeys pictureKeys,
            GamePlayConfigSO gamePlayConfig, Action<int> pulled, Action cleared, Action stuck)
        {
            picture = yarnPicture;
            threads = yarnThreads;
            waitArea = area;
            queue = spoolQueue;
            keys = pictureKeys;
            config = gamePlayConfig;
            onPulled = pulled;
            onCleared = cleared;
            onStuck = stuck;
            pulls = new Pull[picture.Width];
            cellsLeft = picture.TotalCells;
            running = true;
        }

        public void Revive(int count)
        {
            waitArea.Revive(count, config.reviveSpeed, queue);
            running = true;
        }

        public void Boost(Spool spool, float speed)
        {
            spool.Boost(speed);

            for (int column = 0; column < pulls.Length; column++)
                if (pulls[column].Spool == spool) pulls[column].Speed *= speed;
        }

        public void Retarget(Spool from, Spool to)
        {
            for (int column = 0; column < pulls.Length; column++)
            {
                ref Pull pull = ref pulls[column];
                if (pull.Spool != from) continue;

                pull.Spool = to;
                pull.Thread.Target = to.Core;
            }
        }

        private void Update()
        {
            if (pulls != null && !Paused) Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            waitArea.Tick(deltaTime);
            threads.Tick(deltaTime);
            keys.Tick(deltaTime);
            if (!running) return;

            waitArea.RefreshReach(picture);
            int reach = waitArea.Reach;
            int pulled = 0;
            bool pulling = false;

            for (int column = 0; column < pulls.Length; column++)
            {
                ref Pull pull = ref pulls[column];
                if (pull.Spool == null && !TryBegin(column, reach, ref pull)) continue;

                pulling = true;
                pulled += Advance(column, ref pull, deltaTime);
            }

            picture.Apply();

            if (pulled > 0)
            {
                cellsLeft -= pulled;
                onPulled(pulled);
            }

            if (cellsLeft <= 0)
            {
                running = false;
                onCleared();
            }
            else if (!pulling && waitArea.IsSettled && !queue.IsUnlocking && !queue.HasFrontFor(waitArea.FreeSlots))
            {
                running = false;
                onStuck();
            }
        }

        private bool TryBegin(int column, int reach, ref Pull pull)
        {
            for (int row = 0; row < reach; row++)
            {
                YarnColorEntry color = picture.GetCell(column, row);
                if (color == null || !waitArea.HasColor(color, row)) continue;

                int cells = waitArea.Reserve(color, row, picture.GetRun(column, row), out Spool spool);
                if (cells == 0) continue;

                Begin(column, row, cells, color, spool, ref pull);
                return true;
            }

            return false;
        }

        private void Begin(int column, int row, int cells, YarnColorEntry color, Spool spool, ref Pull pull)
        {
            pull.Spool = spool;
            pull.Row = row;
            pull.Cells = cells;
            float boost = spool.PullSpeed;
            float wait = (0.5f * threads.GetDistance(column, spool.Core) + 0.5f * UnityEngine.Random.value) * config.startStagger / boost;
            pull.Thread = threads.Begin(column, row, spool, color.color, cells, wait);
            pull.Delay = config.threadReachDuration / boost + wait;
            pull.Speed = config.cellsPerSecond * boost * (1f + UnityEngine.Random.Range(-config.speedVariation, config.speedVariation));
            pull.Progress = 0f;
            pull.Time = 0f;
        }

        private int Advance(int column, ref Pull pull, float deltaTime)
        {
            if (pull.Delay > 0f)
            {
                pull.Delay -= deltaTime;
                return 0;
            }

            int pulled = 0;
            pull.Time += deltaTime;
            pull.Progress += deltaTime * pull.Speed * Mathf.Lerp(0.25f, 1f, pull.Time / config.speedUpDuration);

            while (pull.Progress >= 1f)
            {
                pull.Progress -= 1f;
                pull.Cells--;
                pulled++;
                keys.Sink(column, pull.Row, picture.RemoveAt(column, pull.Row));
                threads.Kick(pull.Thread, pull.Cells);

                Spool spool = pull.Spool;
                spool.Collect();
                if (spool.IsDone) waitArea.Release(spool);
                if (pull.Cells > 0) continue;

                threads.Release(pull.Thread);
                pull = default;
                return pulled;
            }

            picture.SetProgress(column, pull.Row, pull.Progress);
            pull.Thread.Progress = pull.Progress;
            return pulled;
        }
    }
}
