using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class ScoreFeedback : MonoBehaviour
    {
        private const float RATE_SMOOTH = 4f;

        [SerializeField] private RectTransform layer;
        [SerializeField] private RectTransform star;
        [Tooltip("Chỗ điểm hiện ra trước khi bay lên ngôi sao. Kéo object này trong Scene để chỉnh.")]
        [SerializeField] private RectTransform origin;
        [SerializeField] private ScoreGainLabel labelPrefab;
        [SerializeField] private ParticleFx starFx;
        [SerializeField] private float starFxPixelsPerUnit = 100f;

        private GamePlayConfigSO config;
        private GameTopBar topBar;
        private int pending;
        private int pendingCells;
        private int score;
        private float shownScore;
        private float rate;
        private float cooldown;

        public void Init(GameTopBar gameTopBar, GamePlayConfigSO gamePlayConfig)
        {
            topBar = gameTopBar;
            config = gamePlayConfig;
        }

        public void Add(int cells, int points)
        {
            pendingCells += cells;
            pending += points;
        }

        private void Update()
        {
            if (config != null) Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            float current = deltaTime > 0f ? pendingCells / deltaTime : 0f;
            pendingCells = 0;
            rate = Mathf.Lerp(rate, current, 1f - Mathf.Exp(-RATE_SMOOTH * deltaTime));

            cooldown -= deltaTime;
            if (pending == 0 || cooldown > 0f) return;

            float heat = Mathf.InverseLerp(config.scoreLightRate, config.scoreFullRate, rate);
            cooldown = Mathf.Lerp(config.scoreInterval, config.scoreDenseInterval, heat);
            Emit(pending, heat);
            pending = 0;
        }

        private void Emit(int points, float heat)
        {
            Rect rect = layer.rect;
            Vector2 spread = config.scoreSpread;
            Vector3 offset = new(Random.Range(-spread.x, spread.x) * rect.width, Random.Range(-spread.y, spread.y) * rect.height, 0f);
            Vector3 start = origin.position + layer.TransformVector(offset);

            ScoreGainLabel label = SimplePool2.Spawn(labelPrefab, start, layer.rotation);
            label.transform.SetParent(layer, false);
            label.transform.SetPositionAndRotation(start, layer.rotation);
            label.Init(points, config.scoreHighlight.Evaluate(heat), config.scoreColor.Evaluate(heat));
            label.Fly(star, config, () => Receive(label, points));
        }

        private void Receive(ScoreGainLabel label, int points)
        {
            SimplePool2.Despawn(label.gameObject);

            score += points;
            this.DOKill();
            DOVirtual.Float(shownScore, score, config.scoreCountDuration, ShowScore).SetTarget(this).SetLink(gameObject);

            star.DOKill(true);
            star.DOPunchScale(Vector3.one * config.scoreStarPunch, config.scoreStarPop, 4, 0.6f).SetLink(gameObject);

            ParticleFx fx = SimplePool2.Spawn(starFx, star.position, layer.rotation);
            fx.transform.localScale = Vector3.one * (layer.lossyScale.x * starFxPixelsPerUnit);
            fx.PlayPooled();
        }

        private void ShowScore(float value)
        {
            shownScore = value;
            topBar.SetScore(Mathf.RoundToInt(value));
        }
    }
}
