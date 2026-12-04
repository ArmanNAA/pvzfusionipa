using UnityEngine;

namespace GodFruitNinja
{
    public readonly struct FruitSliceFeedback
    {
        public readonly MelonKind Kind;
        public readonly SliceSource Source;
        public readonly Vector2 Position;
        public readonly Vector2 Direction;
        public readonly Vector2 Velocity;
        public readonly float Width;
        public readonly float Scale;
        public readonly float Range;
        public readonly float Rotation;
        public readonly float CutSpeed;
        public readonly int GestureId;
        public readonly int Combo;
        public readonly Sprite Sprite;

        public float Strength
        {
            get
            {
                if (Source == SliceSource.Manual) return 1f;
                if (Source == SliceSource.GoldRain) return 1f;
                if (Source == SliceSource.Lingering) return 0.55f;
                return 0.32f;
            }
        }

        public Color Color
        {
            get
            {
                switch (Kind)
                {
                    case MelonKind.Ice: return new Color(0.45f, 0.88f, 1f, 1f);
                    case MelonKind.Fire: return new Color(1f, 0.42f, 0.12f, 1f);
                    case MelonKind.Iron: return new Color(0.78f, 0.88f, 1f, 1f);
                    case MelonKind.Hypno: return new Color(0.9f, 0.5f, 1f, 1f);
                    case MelonKind.Gold: return new Color(1f, 0.84f, 0.25f, 1f);
                    case MelonKind.Doom: return new Color(0.75f, 0.4f, 1f, 1f);
                    case MelonKind.Garlic: return new Color(0.98f, 0.95f, 0.83f, 1f);
                    default: return new Color(1f, 0.42f, 0.48f, 1f);
                }
            }
        }

        public FruitSliceFeedback(
            MelonKind kind,
            SliceSource source,
            Vector2 position,
            Vector2 direction,
            Vector2 velocity,
            float width,
            float scale,
            float range,
            float rotation,
            int gestureId,
            int combo,
            Sprite sprite,
            float cutSpeed = 0f)
        {
            Kind = kind;
            Source = source;
            Position = position;
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            Velocity = velocity;
            Width = width;
            Scale = scale;
            Range = range;
            Rotation = rotation;
            CutSpeed = cutSpeed;
            GestureId = gestureId;
            Combo = combo;
            Sprite = sprite;
        }
    }
}
