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

        [Header("Tutorial")]
        [SerializeField] private RectTransform guideLayer;
        [SerializeField] private TutorialGuide guidePrefab;

        private LevelData level;
        private TutorialGuide guide;
        private int pulledCells;
        private bool finished;

        protected override void OnAwake()
        {
            SimplePool2.ClearPool();

            level = LevelLoader.Load(GameConfigSO.Instance.CurrentLevel);
            if (level == null) return;

            view.Init();
            themeView.Init(themes.Find(level.theme));
            topBar.Init(level.difficulty);
            scoreFeedback.Init(topBar, config);
            picture.Init(level, colors);
            threads.Init(picture, worldCamera, config);
            waitArea.Init(level, config, puller.Retarget);
            queue.Init(level, colors, config);
            pictureKeys.Init(level, picture, worldCamera, queue, config);
            puller.Init(picture, threads, waitArea, queue, pictureKeys, config, OnPulled, Win, OnStuck);
            tapInput.Init(worldCamera, queue, waitArea, OnTaken);
            InitBoosters();
            InitIntro();
        }

        private void InitBoosters()
        {
            foreach (BoosterButton booster in boosterButtons)
                booster.Init(boosterCatalog, GameConfigSO.Instance.CurrentLevel);
        }

        private void InitIntro()
        {
            int number = GameConfigSO.Instance.CurrentLevel;
            TutorialEntry tutorial = tutorials.Find(number);
            ObstacleEntry obstacle = FindNewObstacle(number);

            boosters.SetActive(tutorial == null);
            if (tutorial == null && obstacle == null) return;

            tapInput.Locked = true;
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

            tapInput.Locked = false;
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
            guide.Init(tutorial, queue);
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

        private void OnTaken(Spool spool)
        {
            if (guide != null) guide.OnTaken(spool);
        }

        private void OnPulled(int cells, Vector3 position)
        {
            pulledCells += cells;
            scoreFeedback.Add(cells, cells * level.unitsPerCell * config.scorePerCell, position);
            topBar.SetProgress((float)pulledCells / picture.TotalCells);
        }

        public void Win()
        {
            if (!Finish()) return;

            SaveNextLevel();
            UseProfile.WinStreak = config.NextStreak(UseProfile.WinStreak);
            this.PostEvent(EventID.LEVEL_COMPLETE);
            ShowWinAsync().Forget();
        }

        private void OnStuck()
        {
            if (!Finish()) return;

            ReplayAsync().Forget();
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
            await PopupManager.Show<LevelCompleteBox>(box => box.Setup(level, colors, config, UseProfile.WinStreak, coinIcon, PlayNext));
        }

        private void PlayNext() => SceneTransitionManager.Instance.ReloadScene();

        private async Awaitable ReplayAsync()
        {
            ToastManager.Instance.ShowToast("Out of space!");
            await Awaitable.WaitForSecondsAsync(config.resultDelay, destroyCancellationToken);
            SceneTransitionManager.Instance.ReloadScene();
        }
    }
}
