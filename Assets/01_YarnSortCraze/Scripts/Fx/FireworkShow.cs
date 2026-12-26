using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace YarnSortCraze
{
    public class FireworkShow : MonoBehaviour
    {
        [Serializable]
        private class Cue
        {
            public float launchTime;
            public float flightDuration = 0.63f;
            public Vector2 launch;
            public Vector2 apex;
            public float size = 1f;
        }

        [SerializeField] private RectTransform area;
        [SerializeField] private FireworkRocket rocketPrefab;
        [SerializeField] private ParticleFx burstPrefab;
        [SerializeField] private float burstPixelsPerUnit = 20f;
        [SerializeField] private float flightBend = 0.04f;
        [SerializeField] private float trailDrain = 0.2f;
        [SerializeField] private List<Cue> cues = new();

        private Sequence sequence;

        public void Play()
        {
            sequence?.Kill();
            sequence = DOTween.Sequence().SetLink(gameObject);
            foreach (Cue cue in cues) Insert(cue);
        }

        private void Insert(Cue cue)
        {
            float burstAt = cue.launchTime + cue.flightDuration;
            FireworkRocket rocket = null;

            sequence.InsertCallback(cue.launchTime, () => rocket = Launch(cue));
            sequence.InsertCallback(burstAt, () =>
            {
                rocket.Stop();
                Burst(cue);
            });
            sequence.InsertCallback(burstAt + trailDrain, () => SimplePool2.Despawn(rocket.gameObject));
        }

        private FireworkRocket Launch(Cue cue)
        {
            AudioManager.Sfx(AudioKeys.FIREWORK_WHISTLE);
            FireworkRocket rocket = SimplePool2.Spawn(rocketPrefab, GetPoint(cue.launch), Quaternion.identity);
            rocket.Init(area.lossyScale.x);

            Vector2 middle = (cue.launch + cue.apex) * 0.5f;
            middle.x += Mathf.Sign(cue.launch.x - cue.apex.x) * flightBend;
            rocket.Fly(GetPoint(middle), GetPoint(cue.apex), cue.flightDuration);
            return rocket;
        }

        private void Burst(Cue cue)
        {
            AudioManager.Sfx(AudioKeys.FIREWORK_EXPLODE);
            ParticleFx burst = SimplePool2.Spawn(burstPrefab, GetPoint(cue.apex), burstPrefab.transform.rotation);
            burst.transform.localScale = Vector3.one * (area.lossyScale.x * burstPixelsPerUnit * cue.size);
            burst.PlayPooled();
        }

        private Vector3 GetPoint(Vector2 normalized)
        {
            Rect rect = area.rect;
            return area.TransformPoint(new Vector3(rect.x + rect.width * normalized.x, rect.y + rect.height * normalized.y, 0f));
        }
    }
}
