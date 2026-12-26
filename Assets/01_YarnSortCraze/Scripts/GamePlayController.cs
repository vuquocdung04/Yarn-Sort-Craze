using System;
using EventDispatcher;
using UnityEngine;

namespace YarnSortCraze
{
    [DefaultExecutionOrder(-100)]
    public class GamePlayController : Singleton<GamePlayController>
    {
        [Header("Data")]
        [SerializeField] private GamePlayConfigSO config;
        [SerializeField] private YarnColorCatalogSO colors;
        [SerializeField] private TutorialCatalogSO tutorials;
        [SerializeField] private ObstacleCatalogSO obstacles;
        [SerializeField] private ThemeCatalogSO themes;
        [SerializeField] private BoosterCatalogSO boosterCatalog;

        [Header("Scene")]
        [SerializeField] private Camera worldCamera;
        [SerializeField] private GamePlayView view;
        [SerializeField] private GameThemeView themeView;
        [SerializeField] private GameTopBar topBar;
        [SerializeField] private ScoreFeedback scoreFeedback;
        [SerializeField] private RectTransform coinIcon;
        [SerializeField] private YarnPicture picture;
        [SerializeField] private YarnThreads threads;
        [SerializeField] private PictureKeys pictureKeys;
        [SerializeField] private WaitArea waitArea;
        [SerializeField] private SpoolQueue queue;
        [SerializeField] private YarnPuller puller;
        [SerializeField] private SpoolTapInput tapInput;
        [SerializeField] private GameObject boosters;
        [SerializeField] private BoosterButton[] boosterButtons;
        [SerializeField] private BoosterController boosterController;
        [SerializeField] private BoosterGuide boosterGuide;
        [SerializeField] private OutOfMovesBadge outOfMovesBadge;

        [Header("Tutorial")]
        [SerializeField] private RectTransform guideLayer;
        [SerializeField] private TutorialGuide guidePrefab;

        private LevelData level;
        private TutorialGuide guide;
        private int pulledCells;
        private float nextPullSound;
        private bool finished;

        private float Progress => (float)pulledCells / picture.TotalCells;

        protected override void OnAwake()
        {
            SimplePool2.ClearPool();
            AudioManager.Instance.PlayMusic(AudioKeys.MUSIC_LEVEL);

            level = LevelLoader.Load(GameConfigSO.Instance.CurrentLevel);
            if (level == null) return;

            view.Init();
            themeView.Init(themes.Find(level.theme));
            topBar.Init(level.difficulty);
            scoreFeedback.Init(topBar, config);
            picture.Init(level, colors);
            threads.Init(picture, worldCamera, config);
            waitArea.Init(level, config, puller.Retarget, OpenExtraSlot);
            queue.Init(level, colors, config);
            pictureKeys.Init(level, picture, worldCamera, queue, config);
            puller.Init(picture, threads, waitArea, queue, pictureKeys, config, OnPulled, Win, Lose);
            tapInput.Init(worldCamera, queue, waitArea, OnTaken);
            InitBoosters();
            outOfMovesBadge.Init(config);
            InitIntro();
            if (level.difficulty != LevelDifficulty.Normal) SceneTransitionManager.Instance.WaitReveal(PlayHardLevel);
        }

        private static void PlayHardLevel() => AudioManager.Sfx(AudioKeys.HARD_LEVEL);

        private void InitBoosters()
        {
            foreach (BoosterButton booster in boosterButtons)
                booster.Init(boosterCatalog, GameConfigSO.Instance.CurrentLevel, OpenBuyBooster, UseBooster);

            boosterController.Init(worldCamera, picture, pictureKeys, waitArea, queue, puller, config, boosterButtons, SetPaused);
            boosterGuide.Init(boosterController);
        }

        private void InitIntro()
        {
            int number = GameConfigSO.Instance.CurrentLevel;
            TutorialEntry tutorial = tutorials.Find(number);
            ObstacleEntry obstacle = FindNewObstacle(number);

            boosters.SetActive(tutorial == null);
            if (tutorial == null && obstacle == null && !Array.Exists(boosterButtons, booster => booster.IsNew)) return;

            SetPaused(true);
            ShowIntroAsync(tutorial, obstacle).Forget();
        }

        private ObstacleEntry FindNewObstacle(int number)
        {
            bool seen = !GameConfigSO.Instance.Testing && UseProfile.ObstacleIntroLevel >= number;
            return seen ? null : obstacles.Find(number);
        }

        private async Awaitable ShowIntroAsync(TutorialEntry tutorial, ObstacleEntry obstacle)
        {
            await Awaitable.NextFrameAsync(destroyCancellationToken);
            await AwaitableEx.WaitUntil(() => !SceneTransitionManager.Instance.IsRevealPending, destroyCancellationToken);

            if (obstacle != null) await ShowObstacleAsync(obstacle);
            if (tutorial != null) await ShowTutorialAsync(tutorial);
            else await ShowNewBoostersAsync();

            SetPaused(false);
        }

        private async Awaitable ShowNewBoostersAsync()
        {
            foreach (BoosterButton booster in boosterButtons)
            {
                if (!booster.IsNew) continue;

                SetPaused(true);
                await ReadAsync<BoosterUnlockBox>((box, closed) => box.Setup(booster, closed));
                await boosterGuide.PlayAsync(booster);
            }
        }

        private async Awaitable ShowObstacleAsync(ObstacleEntry obstacle)
        {
            await ReadAsync<NewObstacleBox>((box, closed) => box.Setup(obstacle, closed));

            if (!GameConfigSO.Instance.Testing) UseProfile.ObstacleIntroLevel = obstacle.level;
        }

        private async Awaitable ShowTutorialAsync(TutorialEntry tutorial)
        {
            if (tutorial.showMergeRule) await ReadAsync<MergeTutorialBox>((box, closed) => box.Setup(closed));

            guide = Instantiate(guidePrefab, guideLayer);
            guide.Init(tutorial, queue, tutorials.tipHeight + view.BottomInset);
            if (tutorial.forceTaps) await ForceTapsAsync();
        }

        private async Awaitable ForceTapsAsync()
        {
            tapInput.Filter = guide.IsTarget;
            tapInput.Locked = false;

            await AwaitableEx.WaitUntil(() => guide.IsDone && waitArea.IsSettled && !waitArea.IsMerging, destroyCancellationToken);

            tapInput.Filter = null;
        }

        private async Awaitable ReadAsync<T>(Action<T, Action> setup) where T : BaseBox
        {
            bool reading = false;

            await PopupManager.Show<T>(box =>
            {
                reading = true;
                setup(box, () => reading = false);
            });

            await AwaitableEx.WaitUntil(() => !reading, destroyCancellationToken);
        }

        private void OpenExtraSlot()
        {
            if (!tapInput.Locked && tapInput.Filter == null) PauseToReadAsync<ExtraSlotBox>((box, closed) => box.Setup(config.extraSlotPrice, waitArea.AddSlot, closed)).Forget();
        }

        private void OpenBuyBooster(BoosterEntry booster)
        {
            if (!tapInput.Locked) PauseToReadAsync<BuyBoosterBox>((box, closed) => box.Setup(booster, closed)).Forget();
        }

        private void UseBooster(BoosterButton booster)
        {
            if (!tapInput.Locked || boosterGuide.TryPress(booster)) boosterController.Use(booster);
        }

        private async Awaitable PauseToReadAsync<T>(Action<T, Action> setup) where T : BaseBox
        {
            SetPaused(true);
            await ReadAsync(setup);
            SetPaused(false);
        }

        private void SetPaused(bool paused)
        {
            puller.Paused = paused;
            tapInput.Locked = paused || finished;
        }

        private void OnTaken(Spool spool)
        {
            if (guide != null) guide.OnTaken(spool);
        }

        private void OnPulled(int cells)
        {
            pulledCells += cells;
            scoreFeedback.Add(cells, cells * level.unitsPerCell * config.scorePerCell);
            topBar.SetProgress(Progress);
            PlayPullSound();
        }

        private void PlayPullSound()
        {
            if (Time.time < nextPullSound) return;

            nextPullSound = Time.time + config.pullSoundInterval;
            AudioManager.Sfx(AudioKeys.YARN_PULL);
        }

        public void Win()
        {
            if (!Finish()) return;

            AudioManager.Instance.StopMusic();
            SaveNextLevel();
            UseProfile.WinStreak = config.NextStreak(UseProfile.WinStreak);
            this.PostEvent(EventID.LEVEL_COMPLETE);
            ShowWinAsync().Forget();
        }

        public void Lose()
        {
            if (!Finish()) return;

            ShowLoseAsync().Forget();
        }

        private bool Finish()
        {
            if (finished || level == null) return false;

            finished = true;
            tapInput.Locked = true;
            return true;
        }

        private static void SaveNextLevel()
        {
            GameConfigSO game = GameConfigSO.Instance;

            if (game.Testing) game.SetLevelTest(game.LevelTest + 1);
            else UseProfile.Level++;
        }

        private async Awaitable ShowWinAsync()
        {
            await Awaitable.WaitForSecondsAsync(config.winDelay, destroyCancellationToken);
            await PopupManager.Show<LevelCompleteBox>(box => box.Setup(level, colors, config, UseProfile.WinStreak, coinIcon, Reload));
        }

        private async Awaitable ShowLoseAsync()
        {
            await Awaitable.WaitForSecondsAsync(config.loseDelay, destroyCancellationToken);
            await outOfMovesBadge.PlayAsync();

            if (waitArea.CanRevive) await PopupManager.Show<ReviveBox>(box => box.Setup(config, Revive, ShowLevelFailed));
            else ShowLevelFailed();
        }

        private void Revive(int spools)
        {
            finished = false;
            tapInput.Locked = false;
            puller.Revive(spools);
        }

        private void ShowLevelFailed() => PopupManager.Show<LevelFailedBox>(box => box.Setup(Progress, Reload)).Forget();

        private static void Reload() => SceneTransitionManager.Instance.ReloadScene();
    }
}
