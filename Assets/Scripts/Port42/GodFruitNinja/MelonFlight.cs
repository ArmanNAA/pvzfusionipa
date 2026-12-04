using UnityEngine;

namespace GodFruitNinja
{
    public sealed class MelonFlight : MonoBehaviour
    {
        private float sliceReadyTime;
        private float spin;
        private float life;
        private float baseWidth = 1f;
        private SpriteRenderer spriteRenderer;
        private bool keepInsideScreen;

        public MelonKind Kind { get; private set; }
        public Vector2 PreviousPosition { get; private set; }
        public Vector2 Position => transform != null ? (Vector2)transform.position : Vector2.zero;
        public Vector2 Velocity { get; private set; }
        public float Radius { get; private set; }
        public bool Sliced { get; private set; }
        public bool IsSplitMelon { get; private set; }
        public bool HasRebounded { get; private set; }
        public float Scale { get; private set; } = 1f;
        public int SplitDamage { get; private set; }
        public float CutSpeed { get; private set; }
        public bool CountsAsMiss => !IsSplitMelon;
        public Sprite Sprite => spriteRenderer != null ? spriteRenderer.sprite : null;

        public void Initialize(
            MelonKind kind,
            Vector2 position,
            Vector2 velocity,
            Sprite sprite,
            float scale,
            bool constrainHorizontally = false,
            bool hasRebounded = false)
        {
            Kind = kind;
            Velocity = velocity;
            PreviousPosition = position;
            Sliced = false;
            IsSplitMelon = false;
            HasRebounded = hasRebounded;
            keepInsideScreen = constrainHorizontally;
            life = 0f;
            sliceReadyTime = 0f;
            CutSpeed = 0f;
            SplitDamage = 0;
            spin = Random.Range(-220f, 220f);

            transform.position = new Vector3(position.x, position.y, 0f);
            spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingLayerName = "bullet11";
            spriteRenderer.sortingOrder = 10;

            baseWidth = sprite != null ? Mathf.Max(0.01f, sprite.bounds.size.x) : 1f;
            SetScale(scale);
        }

        public void SetScale(float scale)
        {
            Scale = Mathf.Max(0.1f, scale);
            float effective = Scale * (IsSplitMelon ? FruitNinjaSplit.SizeRatio : 1f);
            float targetWidth = 0.95f * effective;
            float uniformScale = targetWidth / Mathf.Max(0.01f, baseWidth);
            transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
            Radius = targetWidth * 0.46f;
        }

        public void ConfigureSplit(int parentDamage, float gameTime)
        {
            if (IsSplitMelon) return;
            IsSplitMelon = true;
            SplitDamage = FruitNinjaSplit.ChildDamage(parentDamage);
            sliceReadyTime = gameTime + FruitNinjaSplit.SliceGrace;
            SetScale(Scale);
        }

        public bool CanSlice(float gameTime)
        {
            return !Sliced && gameTime >= sliceReadyTime;
        }

        public void CaptureCutSpeed(float speed)
        {
            if (!Sliced && speed > CutSpeed)
                CutSpeed = speed;
        }

        public bool Tick(float deltaTime, Rect bounds)
        {
            if (deltaTime <= 0f) return true;
            PreviousPosition = Position;
            life += deltaTime;

            Vector2 g = Physics2D.gravity;
            Vector2 pos = PreviousPosition + Velocity * deltaTime + 0.5f * g * deltaTime * deltaTime;
            Velocity += g * deltaTime;

            if (keepInsideScreen && spriteRenderer != null)
            {
                float halfW = Mathf.Max(Radius, spriteRenderer.bounds.extents.x);
                float minX = bounds.xMin + halfW;
                float maxX = bounds.xMax - halfW;
                if (minX < maxX)
                {
                    if (pos.x < minX)
                    {
                        pos.x = minX;
                        if (Velocity.x < 0f) Velocity = new Vector2(-Velocity.x * 0.6f, Velocity.y);
                    }
                    else if (pos.x > maxX)
                    {
                        pos.x = maxX;
                        if (Velocity.x > 0f) Velocity = new Vector2(-Velocity.x * 0.6f, Velocity.y);
                    }
                }
            }

            transform.position = new Vector3(pos.x, pos.y, 0f);
            transform.Rotate(0f, 0f, spin * deltaTime);

            return life < 14f && pos.y >= bounds.yMin - 4f;
        }

        public bool MarkSliced()
        {
            if (Sliced) return false;
            Sliced = true;
            return true;
        }
    }
}
