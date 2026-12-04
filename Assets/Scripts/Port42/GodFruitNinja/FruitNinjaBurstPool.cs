using System;
using System.Collections.Generic;
using UnityEngine;

namespace GodFruitNinja
{
    public sealed class FruitNinjaBurstPool : MonoBehaviour
    {
        public const int Capacity = 40;
        public const int SecondaryLimit = 28;

        private readonly Stack<FruitNinjaBurst> free = new Stack<FruitNinjaBurst>();
        private readonly List<FruitNinjaBurst> active = new List<FruitNinjaBurst>();
        private GodFruitNinjaController owner;
        private readonly System.Random visualRandom = new System.Random(204202);
        private bool ownsSliceMaterial;

        public Material Material { get; private set; }
        public Material CutMaterial { get; private set; }
        public Material SliceMaterial { get; private set; }
        public GameObject GarlicSplatPrefab { get; private set; }
        public Sprite Dot { get; private set; }
        public Mesh[] Faces { get; private set; }
        public int CreatedCount { get; private set; }
        public int SkippedSecondary { get; private set; }
        public int ActiveCount => active.Count;

        public bool Running
        {
            get
            {
                if (owner != null)
                    return owner.FeedbackRunning;
                return Time.timeScale > 0f;
            }
        }

        public float Range(float min, float max)
        {
            return min + (float)visualRandom.NextDouble() * (max - min);
        }

        public Vector2 Scatter()
        {
            double angle = visualRandom.NextDouble() * Math.PI * 2.0;
            float r = Mathf.Sqrt((float)visualRandom.NextDouble());
            return new Vector2(Mathf.Cos((float)angle) * r, Mathf.Sin((float)angle) * r);
        }

        public void Initialize(Material material)
        {
            if (owner == null)
                owner = GetComponentInParent<GodFruitNinjaController>();

            if (material != null)
                Material = material;
            else if (Material == null)
                Material = new Material(Shader.Find("Sprites/Default"));

            if (GarlicSplatPrefab == null)
            {
                GarlicSplatPrefab = Resources.Load<GameObject>("particle/prefabs/Splat_white_big");
            }

            if (CutMaterial == null)
            {
                Shader cutShader = Resources.Load<Shader>("shaders/fruitslicesprite")
                    ?? Shader.Find("GodFruitNinja/SlicedSprite")
                    ?? Shader.Find("Sprites/Default");
                CutMaterial = new Material(cutShader);
            }

            if (SliceMaterial == null)
            {
                Shader sliceShader = Resources.Load<Shader>("shaders/fruitbladeglow")
                    ?? Shader.Find("GodFruitNinja/BladeGlow")
                    ?? Shader.Find("Sprites/Default");
                SliceMaterial = new Material(sliceShader);
                ownsSliceMaterial = true;
            }

            if (Dot == null)
            {
                const int size = 24;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.name = "切瓜汁液圆点";
                var pixels = new Color[size * size];
                float center = (size - 1) * 0.5f;
                float radius = size * 0.45f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - center;
                        float dy = y - center;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - (d - radius * 0.6f) / Mathf.Max(1f, radius * 0.4f));
                        pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply(false, true);
                Dot = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 24f);
            }

            if (Faces == null)
            {
                Array values = Enum.GetValues(typeof(MelonKind));
                Faces = new Mesh[values.Length];
                for (int i = 0; i < values.Length; i++)
                    Faces[i] = MakeFace((MelonKind)values.GetValue(i));
            }
        }

        public void Prewarm()
        {
            while (CreatedCount < Capacity && CreatedCount < 16)
            {
                FruitNinjaBurst burst = Create();
                burst.gameObject.SetActive(false);
                free.Push(burst);
            }
        }

        private FruitNinjaBurst Create()
        {
            var go = new GameObject("西瓜破碎");
            go.transform.SetParent(transform, false);
            var burst = go.AddComponent<FruitNinjaBurst>();
            burst.Build(this);
            go.SetActive(false);
            CreatedCount++;
            return burst;
        }

        public FruitNinjaBurst Rent(SliceSource source)
        {
            bool secondary = source == SliceSource.Automatic || source == SliceSource.Lingering;
            if (secondary && active.Count >= SecondaryLimit)
            {
                SkippedSecondary++;
                return null;
            }

            FruitNinjaBurst burst = null;
            while (free.Count > 0 && burst == null)
                burst = free.Pop();

            if (burst == null)
            {
                if (CreatedCount < Capacity)
                {
                    burst = Create();
                }
                else if (active.Count > 0)
                {
                    burst = active[0];
                    active.RemoveAt(0);
                }
            }

            if (burst == null) return null;
            burst.gameObject.SetActive(true);
            active.Add(burst);
            return burst;
        }

        public void Release(FruitNinjaBurst burst)
        {
            if (burst == null) return;
            active.Remove(burst);
            if (burst.gameObject != null)
                burst.gameObject.SetActive(false);
            if (!free.Contains(burst))
                free.Push(burst);
        }

        public void Clear()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                FruitNinjaBurst burst = active[i];
                if (burst == null) continue;
                if (burst.gameObject != null)
                    burst.gameObject.SetActive(false);
                if (!free.Contains(burst))
                    free.Push(burst);
            }
            active.Clear();
        }

        private static Mesh MakeFace(MelonKind kind)
        {
            Color rindColor;
            Color fleshColor;
            switch (kind)
            {
                case MelonKind.Ice:
                    rindColor = new Color(0.55f, 0.88f, 1f, 1f);
                    fleshColor = new Color(0.28f, 0.68f, 0.98f, 1f);
                    break;
                case MelonKind.Fire:
                    rindColor = new Color(0.95f, 0.45f, 0.14f, 1f);
                    fleshColor = new Color(1f, 0.62f, 0.16f, 1f);
                    break;
                case MelonKind.Iron:
                    rindColor = new Color(0.75f, 0.8f, 0.88f, 1f);
                    fleshColor = new Color(0.52f, 0.62f, 0.74f, 1f);
                    break;
                case MelonKind.Hypno:
                    rindColor = new Color(0.84f, 0.48f, 0.96f, 1f);
                    fleshColor = new Color(0.96f, 0.62f, 0.94f, 1f);
                    break;
                case MelonKind.Gold:
                    rindColor = new Color(0.98f, 0.8f, 0.2f, 1f);
                    fleshColor = new Color(1f, 0.92f, 0.42f, 1f);
                    break;
                case MelonKind.Doom:
                    rindColor = new Color(0.45f, 0.25f, 0.62f, 1f);
                    fleshColor = new Color(0.72f, 0.34f, 0.95f, 1f);
                    break;
                case MelonKind.Garlic:
                    rindColor = new Color(0.92f, 0.9f, 0.82f, 1f);
                    fleshColor = new Color(0.99f, 0.97f, 0.9f, 1f);
                    break;
                default:
                    rindColor = new Color(0.22f, 0.66f, 0.26f, 1f);
                    fleshColor = new Color(0.96f, 0.28f, 0.34f, 1f);
                    break;
            }

            const int segs = 14;
            var verts = new Vector3[segs + 2];
            var colors = new Color[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segs * 3];

            verts[0] = Vector3.zero;
            colors[0] = fleshColor;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i <= segs; i++)
            {
                float a = Mathf.PI * i / segs;
                float x = Mathf.Cos(a) * 0.5f;
                float y = -Mathf.Sin(a) * 0.32f;
                verts[i + 1] = new Vector3(x, y, 0f);
                colors[i + 1] = rindColor;
                uvs[i + 1] = new Vector2(0.5f + x, 0.5f + y);
                if (i < segs)
                {
                    int t = i * 3;
                    tris[t] = 0;
                    tris[t + 1] = i + 1;
                    tris[t + 2] = i + 2;
                }
            }

            var mesh = new Mesh { name = "瓜肉切面-" + kind };
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (Faces != null)
            {
                for (int i = 0; i < Faces.Length; i++)
                    ReleaseResource(Faces[i]);
                Faces = null;
            }
            if (Dot != null)
            {
                Texture2D tex = Dot.texture;
                ReleaseResource(Dot);
                ReleaseResource(tex);
                Dot = null;
            }
            if (ownsSliceMaterial)
                ReleaseResource(SliceMaterial);
            ReleaseResource(CutMaterial);
        }

        private static void ReleaseResource(UnityEngine.Object resource)
        {
            if (resource != null) Destroy(resource);
        }
    }
}
