using System.Collections.Generic;
using UnityEngine;

namespace YarnSortCraze
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class YarnThreads : MonoBehaviour
    {
        public class Thread
        {
            public int Column;
            public int Row;
            public Transform Target;
            public Vector3 End;
            public float EndDepth;
            public Color Color;
            public float Wait;
            public float Head;
            public float Tail;
            public float Seed;
            public float Lane;
            public float Twist;
            public float Progress;
            public float LooseRows;
            public float MaxLooseRows;
            public int Pulled;
            public Vector2 Sway;
            public Vector2 SwayVelocity;
            public Vector2 LastGather;
            public bool HasGather;
            public bool Releasing;
        }

        private const int SEGMENTS = 26;
        private const float FOLLOW_SPEED = 18f;
        private const float MAX_STEP = 1f / 60f;
        private const float MAX_SWAY = 0.6f;
        private const float SINK_START = 0.7f;

        private readonly List<Thread> threads = new();
        private readonly Stack<Thread> pool = new();
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector2> uvs = new();
        private readonly List<Color> colors = new();
        private readonly List<int> triangles = new();
        private readonly List<int> strandTriangles = new();
        private readonly Vector2[] path = new Vector2[SEGMENTS + 1];
        private readonly Vector3[] points = new Vector3[SEGMENTS + 1];

        private Mesh mesh;
        private YarnPicture picture;
        private Transform view;
        private GamePlayConfigSO config;
        private Vector3 forward;
        private Vector3 up;
        private Vector3 right;
        private float time;

        public void Init(YarnPicture yarnPicture, Camera worldCamera, GamePlayConfigSO gamePlayConfig)
        {
            picture = yarnPicture;
            view = worldCamera.transform;
            config = gamePlayConfig;

            mesh = new Mesh { name = "YarnThreads" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public float GetDistance(int column, Transform target)
        {
            right = view.right;
            float width = Vector3.Dot(picture.GetPoint(picture.Width - 1, 0f) - picture.GetPoint(0f, 0f), right);
            return Mathf.Clamp01(Mathf.Abs(Vector3.Dot(target.position - picture.GetPoint(column, 0f), right)) / width);
        }

        public Thread Begin(int column, int row, Spool spool, Color color, int cells, float wait)
        {
            Transform target = spool.Core;
            Thread thread = pool.Count > 0 ? pool.Pop() : new Thread();
            thread.Column = column;
            thread.Row = row;
            thread.Target = target;
            thread.End = target.position;
            thread.EndDepth = spool.Size > 1 ? config.threadHugeDepth : 0f;
            thread.Color = color.linear;
            thread.Wait = wait;
            thread.Head = 0f;
            thread.Tail = 0f;
            thread.Seed = column * 0.09f;
            thread.Lane = Random.Range(-1f, 1f);
            thread.Twist = Random.value;
            thread.Progress = 0f;
            thread.Pulled = 0;
            thread.MaxLooseRows = Mathf.Max(0, cells - 1);
            thread.LooseRows = Mathf.Min(thread.MaxLooseRows, config.threadLooseRows * Mathf.Clamp01(GetDistance(column, target) * 2f) * Random.Range(0.6f, 1.1f));
            thread.Sway = Vector2.zero;
            thread.SwayVelocity = Vector2.zero;
            thread.HasGather = false;
            thread.Releasing = false;
            threads.Add(thread);
            return thread;
        }

        public void Kick(Thread thread, int cellsLeft)
        {
            thread.Pulled++;
            thread.Progress = 0f;
            thread.MaxLooseRows = Mathf.Max(0, cellsLeft - 1);
            float side = (thread.Pulled & 1) == 0 ? 1f : -1f;
            thread.SwayVelocity += new Vector2(side, 0.5f) * config.threadKick;
        }

        public void Release(Thread thread) => thread.Releasing = true;

        public void Tick(float deltaTime)
        {
            if (threads.Count == 0 && mesh.vertexCount == 0) return;

            time += deltaTime;
            forward = view.forward;
            up = view.up;
            right = view.right;
            float follow = 1f - Mathf.Exp(-FOLLOW_SPEED * deltaTime);
            vertices.Clear();
            uvs.Clear();
            colors.Clear();
            triangles.Clear();
            strandTriangles.Clear();

            for (int i = threads.Count - 1; i >= 0; i--)
            {
                Thread thread = threads[i];
                thread.End = Vector3.Lerp(thread.End, thread.Target.position, follow);

                if (thread.Wait > 0f)
                {
                    thread.Wait -= deltaTime;
                    continue;
                }

                thread.Head = Mathf.MoveTowards(thread.Head, 1f, deltaTime / config.threadReachDuration);
                if (thread.Releasing) thread.Tail += deltaTime / config.threadReleaseDuration;

                if (thread.Tail >= 1f)
                {
                    threads.RemoveAt(i);
                    pool.Push(thread);
                    continue;
                }

                thread.LooseRows = Mathf.MoveTowards(thread.LooseRows, Mathf.Min(thread.LooseRows, thread.MaxLooseRows), deltaTime * config.cellsPerSecond);
                AddThread(thread, deltaTime);
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            triangles.AddRange(strandTriangles);
            mesh.SetTriangles(triangles, 0);
        }

        private void AddThread(Thread thread, float deltaTime)
        {
            Vector3 origin = thread.End;
            float phase = thread.Pulled + thread.Progress;
            float column = thread.Column + 0.2f * Mathf.Sin(phase * Mathf.PI);
            float row = thread.Row + thread.LooseRows + 0.35f + 0.25f * Mathf.Cos(phase * Mathf.PI * 2f);

            Vector2 start = ToPlane(picture.GetPoint(column, picture.ClampToView(row)) - origin);
            Vector2 rail = ToPlane(picture.GetPoint(thread.Column, -1.5f) - origin);

            float lane = thread.Column / (picture.Width - 1f) - 0.5f;
            Vector2 end = new(lane * config.threadBundleWidth, 0f);
            Vector2 gather = new(Mathf.Lerp(start.x, end.x, config.threadGather + thread.Lane * 0.025f), rail.y + thread.Lane * 0.05f);
            Swing(thread, gather, deltaTime);
            gather += thread.Sway;

            float curl = config.threadCurl;
            Vector2 startTangent = new((gather.x - start.x) * Mathf.Lerp(1f, 0.1f, curl), (gather.y - start.y) * Mathf.Lerp(1f, 2.2f, curl));
            Vector2 gatherTangent = new((end.x - start.x) * Mathf.Lerp(0.5f, 0.9f, curl), (end.y - start.y) * Mathf.Lerp(0.5f, 0.08f, curl));
            Vector2 endTangent = new((end.x - gather.x) * Mathf.Lerp(1f, 0.25f, curl), (end.y - gather.y) * Mathf.Lerp(1f, 2.2f, curl));

            float head = 1f - (1f - thread.Head) * (1f - thread.Head);
            float tail = thread.Tail * thread.Tail;
            float slack = config.threadWave * (1f + 2.5f * (1f - head) + 3f * tail);

            for (int i = 0; i <= SEGMENTS; i++)
            {
                float t = Mathf.Lerp(tail, head, (float)i / SEGMENTS);
                path[i] = t < 0.4f
                    ? Hermite(start, startTangent, gather, gatherTangent * 0.8f, t / 0.4f)
                    : Hermite(gather, gatherTangent * 1.2f, end, endTangent, (t - 0.4f) / 0.6f);
            }

            float turns = config.threadWaveCount * Mathf.PI * 2f;

            for (int i = 0; i <= SEGMENTS; i++)
            {
                float t = Mathf.Lerp(tail, head, (float)i / SEGMENTS);
                float phaseAngle = t * turns - time * config.threadWaveSpeed + thread.Seed;
                float wave = (Mathf.Sin(phaseAngle) + 0.35f * Mathf.Sin(phaseAngle * 1.9f + 1.3f)) * slack * Mathf.Sin(t * Mathf.PI);

                Vector2 direction = (path[Mathf.Min(i + 1, SEGMENTS)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 point = path[i] + new Vector2(-direction.y, direction.x) * wave;
                float depth = Mathf.SmoothStep(config.threadBackDepth, thread.EndDepth, Mathf.InverseLerp(SINK_START, 1f, t));
                points[i] = origin + right * point.x + up * point.y + forward * depth;
            }

            float flow = phase * config.threadFlow + thread.Twist;
            Vector3 shadowOffset = right * config.threadShadowOffset.x + up * config.threadShadowOffset.y;
            AddRibbon(shadowOffset, config.threadWidth * 1.5f, Color.clear, 0f, triangles);
            AddRibbon(Vector3.zero, config.threadWidth, thread.Color, flow, strandTriangles);
        }

        private void Swing(Thread thread, Vector2 gather, float deltaTime)
        {
            Vector2 world = gather + ToPlane(thread.End);
            if (thread.HasGather) thread.Sway -= world - thread.LastGather;
            thread.LastGather = world;
            thread.HasGather = true;

            for (float left = deltaTime; left > 0f; left -= MAX_STEP)
            {
                float step = Mathf.Min(left, MAX_STEP);
                thread.SwayVelocity += (-config.threadSpring * thread.Sway - config.threadDamping * thread.SwayVelocity) * step;
                thread.Sway += thread.SwayVelocity * step;
            }

            thread.Sway = Vector2.ClampMagnitude(thread.Sway, MAX_SWAY);
        }

        private void AddRibbon(Vector3 offset, float width, Color color, float flow, List<int> target)
        {
            int first = vertices.Count;
            float length = 0f;

            for (int i = 0; i <= SEGMENTS; i++)
            {
                if (i > 0) length += ToPlane(points[i] - points[i - 1]).magnitude;

                Vector3 tangent = points[Mathf.Min(i + 1, SEGMENTS)] - points[Mathf.Max(i - 1, 0)];
                tangent -= forward * Vector3.Dot(tangent, forward);
                Vector3 side = Vector3.Cross(tangent, forward).normalized * (width * 0.5f);
                Vector3 point = points[i] + offset;

                vertices.Add(point - side);
                vertices.Add(point + side);
                uvs.Add(new Vector2(length - flow, -1f));
                uvs.Add(new Vector2(length - flow, 1f));
                colors.Add(color);
                colors.Add(color);

                if (i == SEGMENTS) break;

                int v = first + i * 2;
                target.Add(v);
                target.Add(v + 1);
                target.Add(v + 2);
                target.Add(v + 2);
                target.Add(v + 1);
                target.Add(v + 3);
            }
        }

        private Vector2 ToPlane(Vector3 vector) => new(Vector3.Dot(vector, right), Vector3.Dot(vector, up));

        private static Vector2 Hermite(Vector2 from, Vector2 fromTangent, Vector2 to, Vector2 toTangent, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return (2f * t3 - 3f * t2 + 1f) * from + (t3 - 2f * t2 + t) * fromTangent + (3f * t2 - 2f * t3) * to + (t3 - t2) * toTangent;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
