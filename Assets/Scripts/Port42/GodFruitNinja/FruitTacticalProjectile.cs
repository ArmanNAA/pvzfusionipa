using UnityEngine;

namespace GodFruitNinja
{
    public sealed class FruitTacticalProjectile : Bullet
    {
        public const float FlightDuration = 0.5f;

        private GodFruitNinjaController controller;
        private Vector2 origin;
        private Vector2 initialVelocity;
        private SpriteRenderer body;
        private bool landed;

        public MelonKind Kind { get; private set; }
        public Vector2 Landing { get; private set; }
        public float Scale { get; private set; } = 1f;
        public float Age { get; private set; }

        public void Initialize(
            Board owner,
            MelonKind kind,
            Sprite sprite,
            Vector2 start,
            Vector2 landing,
            int row,
            int damage,
            float scale)
        {
            Kind = kind;
            Landing = landing;
            Scale = Mathf.Max(0.1f, scale);
            theBulletRow = row;
            theBulletDamage = damage;
            Age = 0f;
            landed = false;
            origin = start;

            if (owner != null)
                controller = owner.GetComponent<GodFruitNinjaController>();

            Vector2 g = Physics2D.gravity;
            initialVelocity = (landing - start - 0.5f * g * FlightDuration * FlightDuration) / FlightDuration;

            transform.position = new Vector3(start.x, start.y, 0f);
            body = gameObject.GetComponent<SpriteRenderer>();
            if (body == null) body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = sprite;
            body.sortingLayerName = "bullet11";
            body.sortingOrder = 15;

            float width = sprite != null ? Mathf.Max(0.01f, sprite.bounds.size.x) : 1f;
            float s = (0.95f * Scale) / width;
            transform.localScale = new Vector3(s, s, 1f);
        }

        public bool TickFlight(float deltaTime)
        {
            if (landed) return false;
            Age += Mathf.Max(0f, deltaTime);
            float t = Mathf.Min(FlightDuration, Age);
            Vector2 g = Physics2D.gravity;
            Vector2 pos = origin + initialVelocity * t + 0.5f * g * t * t;
            transform.position = new Vector3(pos.x, pos.y, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, -300f * Age);

            if (Age >= FlightDuration)
            {
                HitLand();
                return false;
            }
            return true;
        }

        public override void HitLand()
        {
            if (landed) return;
            landed = true;
            transform.position = new Vector3(Landing.x, Landing.y, 0f);
            if (controller != null)
                controller.ResolveTacticalImpact(Kind, Landing, theBulletRow, theBulletDamage, Scale);
            Destroy(gameObject);
        }

        public override void Tick(float dt)
        {
        }

        protected override void FixedUpdate()
        {
        }

        public void Cancel()
        {
            landed = true;
            if (gameObject != null)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }
    }
}
