using System;
using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class CoinFlight : MonoBehaviour
    {
        [SerializeField] private RectTransform layer;
        [SerializeField] private FlyingCoin coinPrefab;
        [SerializeField] private int maxCoins = 8;
        [SerializeField] private float duration = 0.65f;
        [SerializeField] private float stagger = 0.045f;
        [SerializeField] private float spread = 142f;
        [SerializeField] private float arc = 105f;
        [SerializeField] private float targetPunch = 0.25f;

        public void Play(int amount, Vector3 from, Transform target, Action onFirst, Action onDone)
        {
            int count = Mathf.Clamp(amount, 1, maxCoins);
            int arrived = 0;
            AudioManager.Sfx(AudioKeys.COIN_SPAWN);

            for (int i = 0; i < count; i++)
            {
                FlyingCoin coin = SimplePool2.Spawn(coinPrefab, from, layer.rotation);
                coin.transform.SetParent(layer, false);
                coin.transform.SetPositionAndRotation(from, layer.rotation);
                coin.Init(i * 3);

                Vector3 scatter = from + layer.TransformVector(UnityEngine.Random.insideUnitCircle * spread);
                Vector3 bend = (scatter + target.position) * 0.5f + layer.TransformVector(Vector3.right * arc);

                coin.Fly(scatter, bend, target.position, i * stagger, duration, () =>
                {
                    AudioManager.Sfx(AudioKeys.COIN_LAND);
                    SimplePool2.Despawn(coin.gameObject);
                    target.DOKill(true);
                    target.DOPunchScale(Vector3.one * targetPunch, 0.2f, 4, 0.5f).SetLink(target.gameObject);

                    arrived++;
                    if (arrived == 1) onFirst?.Invoke();
                    if (arrived == count) onDone?.Invoke();
                });
            }
        }
    }
}
