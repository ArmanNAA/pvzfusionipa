using UnityEngine;

namespace GodFruitNinja
{
    public sealed class FruitNinjaBurst : MonoBehaviour
    {
        private sealed class Fragment
        {
            public Transform Pivot;
            public SpriteRenderer Renderer;
            public Vector2 Origin;
            public Vector2 Velocity;
            public float Spin;
            public float Angle;
        }

        private sealed class Half
        {
            public Transform Pivot;
            public SpriteRenderer Renderer;
            public MeshRenderer Face;
            public MaterialPropertyBlock Properties;
        }

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int CutNormalId = Shader.PropertyToID("_CutNormal");
        private static readonly int CutCenterId = Shader.PropertyToID("_CutCenter");
        private static readonly int CutSideId = Shader.PropertyToID("_CutSide");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly Fragment[] fragments = new Fragment[14];
        private readonly Fragment[] droplets = new Fragment[12];
        private readonly Half[] halves = new Half[2];

        private LineRenderer ring;
        private LineRenderer cut;
        private LineRenderer glow;
        private ParticleSystem garlicSplat;
        private FruitNinjaBurstPool pool;
        private FruitSliceFeedback data;
        private MaterialPropertyBlock faceProperties;

        private float radius;
        private float elapsed;
        private float duration;
        private float hold;
        private bool enhanced;
        private int fragmentCount;
        private int dropletCount;
        private Vector2 normal;

        public SliceSource Source => data.Source;
        public float Age => elapsed;

        public static void Prewarm(Transform parent, Material material)
        {
            FruitNinjaBurstPool p = GetPool(parent, material);
            p?.Prewarm();
        }

        private static FruitNinjaBurstPool GetPool(Transform parent, Material material)
        {
            if (parent == null) return null;
            FruitNinjaBurstPool p = parent.GetComponent<FruitNinjaBurstPool>();
            if (p == null) p = parent.gameObject.AddComponent<FruitNinjaBurstPool>();
            p.Initialize(material);
            return p;
        }

        public static void Create(
            Transform parent,
            Vector2 position,
            float range,
            Sprite[] splats,
            float fruitWidth,
            Vector2 velocity,
            Material material,
            MelonKind kind,
            float effectScale = 1f)
        {
            var feedback = new FruitSliceFeedback(
                kind,
                SliceSource.Tactical,
                position,
                Vector2.right,
                velocity,
                fruitWidth,
                effectScale,
                range,
                0f,
                0,
                0,
                null,
                0f);
            Emit(parent, material, splats, feedback, 8, false);
        }

        public static void Emit(
            Transform parent,
            Material material,
            Sprite[] splats,
            FruitSliceFeedback data,
            int count,
            bool enhanced)
        {
            FruitNinjaBurstPool p = GetPool(parent, material);
            if (p == null) return;
            FruitNinjaBurst burst = p.Rent(data.Source);
            if (burst != null)
                burst.Play(splats, data, count, enhanced);
        }

        internal void Build(FruitNinjaBurstPool owner)
        {
            pool = owner;
            faceProperties = new MaterialPropertyBlock();

            ring = MakeLine("伤害范围", 48, 22, true);
            glow = MakeLine("切口辉光", 2, 24, false);
            cut = MakeLine("切口亮线", 2, 25, false);

            for (int i = 0; i < fragments.Length; i++)
                fragments[i] = MakeFragment("瓜皮瓜肉碎块", 21);

            for (int i = 0; i < droplets.Length; i++)
                droplets[i] = MakeFragment("汁液火星", 23);

            for (int i = 0; i < 2; i++)
            {
                var root = new GameObject("切开的半瓜");
                root.transform.SetParent(transform, false);

                var shell = new GameObject("瓜壳");
                shell.transform.SetParent(root.transform, false);
                var sr = shell.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = "bullet11";
                sr.sortingOrder = 19;
                if (pool != null && pool.CutMaterial != null)
                    sr.sharedMaterial = pool.CutMaterial;

                var faceGo = new GameObject("瓜肉切面");
                faceGo.transform.SetParent(root.transform, false);
                faceGo.AddComponent<MeshFilter>();
                var mr = faceGo.AddComponent<MeshRenderer>();
                mr.sortingLayerName = "bullet11";
                mr.sortingOrder = 20;
                mr.sharedMaterial = pool != null && pool.Material != null
                    ? pool.Material
                    : new Material(Shader.Find("Sprites/Default"));

                halves[i] = new Half
                {
                    Pivot = root.transform,
                    Renderer = sr,
                    Face = mr,
                    Properties = new MaterialPropertyBlock(),
                };
            }
        }

        private LineRenderer MakeLine(string goName, int count, int order, bool loop)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = loop;
            lr.positionCount = count;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.sortingLayerName = "bullet11";
            lr.sortingOrder = order;
            if (pool != null)
                lr.sharedMaterial = loop ? pool.Material : (pool.SliceMaterial ?? pool.Material);
            return lr;
        }

        private Fragment MakeFragment(string goName, int order)
        {
            var pivot = new GameObject(goName);
            pivot.transform.SetParent(transform, false);
            var texGo = new GameObject("贴图");
            texGo.transform.SetParent(pivot.transform, false);
            var sr = texGo.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "bullet11";
            sr.sortingOrder = order;
            return new Fragment
            {
                Pivot = pivot.transform,
                Renderer = sr,
            };
        }

        private void Play(Sprite[] splats, FruitSliceFeedback feedback, int count, bool useEnhanced)
        {
            data = feedback;
            enhanced = useEnhanced;
            elapsed = 0f;
            radius = Mathf.Max(0.25f, feedback.Range);
            duration = useEnhanced ? 0.56f : 0.42f;
            hold = 0.08f;

            Vector2 dir = feedback.Direction.sqrMagnitude > 0.0001f ? feedback.Direction.normalized : Vector2.right;
            normal = new Vector2(-dir.y, dir.x);
            transform.position = new Vector3(feedback.Position.x, feedback.Position.y, 0f);

            int maxFrags = splats != null && splats.Length > 0 ? Mathf.Clamp(count, 0, fragments.Length) : 0;
            fragmentCount = maxFrags;
            for (int i = 0; i < fragments.Length; i++)
            {
                Fragment frag = fragments[i];
                bool active = i < fragmentCount;
                frag.Pivot.gameObject.SetActive(active);
                if (!active) continue;

                frag.Renderer.sprite = splats[i % splats.Length];
                frag.Origin = pool.Scatter() * (feedback.Width * 0.25f);
                Vector2 outDir = pool.Scatter().normalized;
                if (outDir.sqrMagnitude < 0.001f) outDir = Vector2.up;
                frag.Velocity = outDir * pool.Range(2.2f, 5.8f) + feedback.Velocity * 0.35f;
                frag.Spin = pool.Range(-360f, 360f);
                frag.Angle = pool.Range(0f, 360f);
                frag.Pivot.localPosition = frag.Origin;
                frag.Pivot.localScale = Vector3.one * pool.Range(0.45f, 0.85f) * Mathf.Max(0.6f, feedback.Scale);
            }

            dropletCount = pool != null && pool.Dot != null ? (useEnhanced ? droplets.Length : 7) : 0;
            for (int i = 0; i < droplets.Length; i++)
            {
                Fragment drop = droplets[i];
                bool active = i < dropletCount;
                drop.Pivot.gameObject.SetActive(active);
                if (!active) continue;

                drop.Renderer.sprite = pool.Dot;
                drop.Origin = Vector2.zero;
                Vector2 dir2 = (dir * (i % 2 == 0 ? 1f : -1f) + pool.Scatter() * 0.8f).normalized;
                drop.Velocity = dir2 * pool.Range(3f, 8.5f) + feedback.Velocity * 0.25f;
                drop.Spin = 0f;
                drop.Angle = 0f;
                drop.Pivot.localPosition = Vector3.zero;
                drop.Pivot.localScale = Vector3.one * pool.Range(0.25f, 0.55f);
            }

            bool showHalves = feedback.Sprite != null && feedback.Source != SliceSource.Tactical;
            for (int i = 0; i < 2; i++)
            {
                Half half = halves[i];
                half.Pivot.gameObject.SetActive(showHalves);
                if (!showHalves) continue;

                half.Renderer.sprite = feedback.Sprite;
                float spriteW = Mathf.Max(0.01f, feedback.Sprite.bounds.size.x);
                float scale = Mathf.Max(0.2f, feedback.Width / spriteW);
                half.Pivot.localScale = new Vector3(scale, scale, 1f);
                half.Pivot.localPosition = Vector3.zero;
                half.Pivot.localRotation = Quaternion.Euler(0f, 0f, feedback.Rotation);

                half.Renderer.GetPropertyBlock(half.Properties);
                if (feedback.Sprite.texture != null)
                    half.Properties.SetTexture(MainTexId, feedback.Sprite.texture);
                half.Properties.SetVector(CutNormalId, new Vector4(normal.x, normal.y, 0f, 0f));
                half.Properties.SetVector(CutCenterId, new Vector4(0.5f, 0.5f, 0f, 0f));
                half.Properties.SetFloat(CutSideId, i == 0 ? 1f : -1f);
                half.Renderer.SetPropertyBlock(half.Properties);

                if (pool.Faces != null && (int)feedback.Kind < pool.Faces.Length && pool.Faces[(int)feedback.Kind] != null)
                {
                    half.Face.gameObject.SetActive(true);
                    MeshFilter mf = half.Face.GetComponent<MeshFilter>();
                    if (mf != null) mf.sharedMesh = pool.Faces[(int)feedback.Kind];
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + (i == 0 ? 0f : 180f);
                    half.Face.transform.localRotation = Quaternion.Euler(0f, 0f, angle - feedback.Rotation);
                }
                else
                {
                    half.Face.gameObject.SetActive(false);
                }
            }

            if (feedback.Kind == MelonKind.Garlic)
                PlayGarlicSplat();

            Render();
        }

        private void PlayGarlicSplat()
        {
            if (pool == null || pool.GarlicSplatPrefab == null) return;
            if (garlicSplat == null)
            {
                GameObject go = Instantiate(pool.GarlicSplatPrefab, transform, false);
                go.name = "蒜瓜白色破碎";
                garlicSplat = go.GetComponent<ParticleSystem>();
                var rend = go.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.sortingLayerName = "bullet11";
                    rend.sortingOrder = 22;
                }
            }
            if (garlicSplat != null)
            {
                garlicSplat.gameObject.SetActive(true);
                garlicSplat.Play(true);
            }
        }

        public void Tick(float deltaTime)
        {
            if (!gameObject.activeSelf) return;
            elapsed += deltaTime;
            if (elapsed >= duration)
            {
                if (garlicSplat != null)
                    garlicSplat.gameObject.SetActive(false);
                pool?.Release(this);
                return;
            }
            Render();
        }

        private void Update()
        {
            if (pool != null && !pool.Running) return;
            Tick(Time.deltaTime);
        }

        private void Render()
        {
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float fade = 1f - t;
            Color tint = data.Color;

            if (ring != null)
            {
                int count = ring.positionCount;
                float r = radius * Mathf.Lerp(0.45f, 1.05f, Mathf.Sin(t * Mathf.PI * 0.5f));
                for (int i = 0; i < count; i++)
                {
                    float a = (Mathf.PI * 2f * i) / count;
                    ring.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
                }
                ring.startWidth = ring.endWidth = Mathf.Lerp(0.11f, 0.02f, t);
                Color rc = new Color(tint.r, tint.g, tint.b, fade * 0.65f);
                ring.startColor = ring.endColor = rc;
            }

            float slashHalf = Mathf.Max(0.8f, data.Width * 1.45f) * Mathf.Lerp(0.5f, 1.35f, Mathf.Min(1f, t * 3f));
            Vector3 d3 = new Vector3(data.Direction.x, data.Direction.y, 0f) * slashHalf;
            float slashAlpha = Mathf.Clamp01(1f - Mathf.Max(0f, elapsed - hold) / Mathf.Max(0.05f, duration - hold));

            if (cut != null)
            {
                cut.SetPosition(0, -d3);
                cut.SetPosition(1, d3);
                cut.startWidth = cut.endWidth = Mathf.Lerp(0.16f, 0.02f, t);
                Color c = new Color(1f, 1f, 1f, slashAlpha);
                cut.startColor = cut.endColor = c;
            }

            if (glow != null)
            {
                glow.SetPosition(0, -d3 * 1.15f);
                glow.SetPosition(1, d3 * 1.15f);
                glow.startWidth = glow.endWidth = Mathf.Lerp(0.36f, 0.05f, t);
                Color gc = new Color(tint.r, tint.g, tint.b, slashAlpha * 0.85f);
                glow.startColor = glow.endColor = gc;
            }

            Vector2 g = Physics2D.gravity * 0.55f;
            for (int i = 0; i < fragmentCount; i++)
            {
                Fragment f = fragments[i];
                f.Pivot.localPosition = f.Origin + f.Velocity * elapsed + 0.5f * g * elapsed * elapsed;
                f.Pivot.localRotation = Quaternion.Euler(0f, 0f, f.Angle + f.Spin * elapsed);
                f.Renderer.color = new Color(tint.r, tint.g, tint.b, fade);
            }

            for (int i = 0; i < dropletCount; i++)
            {
                Fragment d = droplets[i];
                d.Pivot.localPosition = d.Origin + d.Velocity * elapsed + 0.5f * g * elapsed * elapsed;
                d.Renderer.color = new Color(tint.r, tint.g, tint.b, fade * 0.9f);
            }

            for (int i = 0; i < 2; i++)
            {
                Half half = halves[i];
                if (!half.Pivot.gameObject.activeSelf) continue;
                float sign = i == 0 ? 1f : -1f;
                Vector2 sep = normal * (sign * 0.8f * elapsed) + data.Velocity * (elapsed * 0.35f) + 0.5f * g * elapsed * elapsed;
                half.Pivot.localPosition = sep;
                half.Pivot.localRotation = Quaternion.Euler(0f, 0f, data.Rotation + sign * 42f * elapsed);
                half.Renderer.color = new Color(1f, 1f, 1f, fade);

                if (faceProperties != null && half.Face.gameObject.activeSelf)
                {
                    faceProperties.SetColor(ColorId, new Color(1f, 1f, 1f, fade));
                    half.Face.SetPropertyBlock(faceProperties);
                }
            }
        }
    }
}
