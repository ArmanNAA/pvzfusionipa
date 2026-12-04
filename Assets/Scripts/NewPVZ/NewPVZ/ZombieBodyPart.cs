using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NewPVZ
{
    [RequireComponent(typeof(SortingGroup))]
    public class ZombieBodyPart : Particle
    {
        private const float simulationStep = 1f / 120f;

        [Header("抛射")]
        public Vector2 launchAngle = new Vector2(55f, 80f);
        public Vector2 launchSpeed = new Vector2(1.8f, 3.2f);
        public Vector2 spinSpeed = new Vector2(180f, 360f);
        [Min(0.01f)]
        public float gravity = 12f;

        [Header("落地与淡出")]
        [Range(0.1f, 0.8f)]
        public float bounce = 0.35f;
        [Min(0f)]
        public float groundHoldTime = 0.4f;
        [Min(0.01f)]
        public float fadeDuration = 0.4f;
        [Min(0.1f)]
        public float maxLifetime = 3f;

        public int BounceCount { get; private set; }
        public bool HasLanded { get; private set; }
        public float Opacity { get; private set; } = 1f;
        public Vector2 Velocity => velocity;

        private readonly List<Transform> snapshotNodes = new List<Transform>();
        private readonly Dictionary<Transform, Transform> snapshotMap = new Dictionary<Transform, Transform>();
        private readonly List<SpriteRenderer> allRenderers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> activeRenderers = new List<SpriteRenderer>();
        private readonly List<Vector2[]> activeVertices = new List<Vector2[]>();
        private readonly List<Color> colors = new List<Color>();

        private SortingGroup sortingGroup;
        private Vector2 velocity;
        private float angularVelocity;
        private float floorY;
        private float age;
        private float landedTime;
        private int usedNodes;

        public static bool CanCapture(SpriteRenderer renderer)
        {
            return renderer != null &&
                   renderer.enabled &&
                   renderer.gameObject.activeInHierarchy &&
                   renderer.sprite != null &&
                   renderer.color.a > 0.001f;
        }

        public void Capture(SpriteRenderer[] sources, float groundY, SortingGroup sourceGroup)
        {
            ClearSnapshot();
            floorY = groundY;
            if (sources == null || sources.Length == 0)
            {
                Die();
                return;
            }

            if (sortingGroup == null)
                sortingGroup = GetComponent<SortingGroup>();
            if (sortingGroup != null && sourceGroup != null)
            {
                sortingGroup.sortingLayerID = sourceGroup.sortingLayerID;
                sortingGroup.sortingOrder = sourceGroup.sortingOrder + 1;
            }

            for (int i = 0; i < sources.Length; i++)
            {
                SpriteRenderer src = sources[i];
                if (!CanCapture(src)) continue;

                Transform node = CopyTransform(src.transform);
                if (node == null) continue;
                if (!node.TryGetComponent(out SpriteRenderer dst))
                    dst = node.gameObject.AddComponent<SpriteRenderer>();

                dst.sprite = src.sprite;
                dst.color = src.color;
                dst.flipX = src.flipX;
                dst.flipY = src.flipY;
                dst.drawMode = src.drawMode;
                dst.size = src.size;
                dst.sortingLayerID = src.sortingLayerID;
                dst.sortingOrder = src.sortingOrder;
                dst.maskInteraction = src.maskInteraction;
                dst.spriteSortPoint = src.spriteSortPoint;
                dst.gameObject.layer = src.gameObject.layer;
                dst.enabled = true;

                activeRenderers.Add(dst);
                activeVertices.Add(SpriteContactGeometry.GetVertices(src.sprite));
                colors.Add(src.color);
                if (!allRenderers.Contains(dst))
                    allRenderers.Add(dst);
            }

            if (activeRenderers.Count == 0)
                Die();
        }

        private Transform CopyTransform(Transform source)
        {
            if (source == null) return null;
            if (snapshotMap.TryGetValue(source, out Transform existing))
                return existing;

            Transform node;
            if (usedNodes < snapshotNodes.Count)
            {
                node = snapshotNodes[usedNodes++];
            }
            else
            {
                node = new GameObject("BodyPartSnapshot").transform;
                snapshotNodes.Add(node);
                usedNodes++;
            }

            snapshotMap.Add(source, node);
            Transform parent = source.parent != null && source.parent != transform ? CopyTransform(source.parent) : null;
            node.SetParent(parent != null ? parent : transform, false);
            node.localPosition = source.localPosition;
            node.localRotation = source.localRotation;
            node.localScale = source.localScale;
            return node;
        }

        private void ClearSnapshot()
        {
            for (int i = 0; i < allRenderers.Count; i++)
            {
                SpriteRenderer sr = allRenderers[i];
                if (sr != null)
                {
                    sr.enabled = false;
                    sr.sprite = null;
                }
            }
            for (int i = 0; i < snapshotNodes.Count; i++)
            {
                if (snapshotNodes[i] != null)
                    snapshotNodes[i].SetParent(transform, false);
            }
            snapshotMap.Clear();
            activeRenderers.Clear();
            activeVertices.Clear();
            colors.Clear();
            usedNodes = 0;
        }

        public override void InitData()
        {
            base.InitData();
            ClearSnapshot();
            BounceCount = 0;
            HasLanded = false;
            Opacity = 1f;
            age = 0f;
            landedTime = 0f;
        }

        public override void Play()
        {
            base.Play();
            float deg = Random.Range(launchAngle.x, launchAngle.y);
            float spd = Random.Range(launchSpeed.x, launchSpeed.y);
            float rad = deg * Mathf.Deg2Rad;
            float dirX = Random.value < 0.5f ? -1f : 1f;
            velocity = new Vector2(Mathf.Cos(rad) * spd * dirX, Mathf.Sin(rad) * spd);
            float spin = Random.Range(spinSpeed.x, spinSpeed.y);
            angularVelocity = (Random.value < 0.5f ? -1f : 1f) * spin;
            BounceCount = 0;
            HasLanded = false;
            Opacity = 1f;
            age = 0f;
            landedTime = 0f;
        }

        public override void OnUpdate(float dt)
        {
            if (IsReleased || !isActiveAndEnabled || activeRenderers.Count == 0)
                return;

            float maxLife = Mathf.Max(0.1f, maxLifetime);
            float rem = Mathf.Min(dt, Mathf.Max(0f, maxLife - age));
            while (rem > 0f && !IsReleased)
            {
                float step = Mathf.Min(simulationStep, rem);
                age += step;
                if (!HasLanded)
                {
                    SimulateFlight(step);
                }
                else
                {
                    landedTime += step;
                    float fadeDur = Mathf.Max(0.01f, fadeDuration);
                    float t = Mathf.Clamp01((landedTime - groundHoldTime) / fadeDur);
                    Opacity = 1f - t;
                    for (int i = 0; i < activeRenderers.Count; i++)
                    {
                        Color c = colors[i];
                        c.a *= Opacity;
                        activeRenderers[i].color = c;
                    }
                    if (Opacity <= 0f)
                    {
                        Die();
                        return;
                    }
                }
                rem -= step;
            }

            if (!IsReleased && age >= maxLife - 0.0001f)
                Die();
        }

        private void SimulateFlight(float dt)
        {
            velocity.y -= Mathf.Max(0.01f, gravity) * dt;
            transform.position += new Vector3(velocity.x * dt, velocity.y * dt, 0f);
            transform.Rotate(Vector3.forward, angularVelocity * dt, Space.Self);

            float minBottom = float.PositiveInfinity;
            for (int i = 0; i < activeRenderers.Count; i++)
            {
                float b = SpriteContactGeometry.GetBottom(activeRenderers[i], activeVertices[i]);
                if (b < minBottom) minBottom = b;
            }

            if (minBottom <= floorY)
            {
                float correction = floorY - minBottom;
                transform.position += new Vector3(0f, correction, 0f);
                if (velocity.y < 0f)
                {
                    if (BounceCount < 1 && Mathf.Abs(velocity.y) > 0.8f)
                    {
                        velocity.y = -velocity.y * Mathf.Clamp(bounce, 0.1f, 0.8f);
                        velocity.x *= 0.6f;
                        angularVelocity *= 0.5f;
                        BounceCount++;
                    }
                    else
                    {
                        velocity = Vector2.zero;
                        angularVelocity = 0f;
                        HasLanded = true;
                    }
                }
            }
        }

        internal override void ResetForPool()
        {
            base.ResetForPool();
            ClearSnapshot();
        }
    }
}
