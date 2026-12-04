using UnityEngine;
using PlantType = MixData.PlantType;

namespace WalnutTetris
{
    public static class WalnutTetrisConfig
    {
        internal sealed class LabelLayout
        {
            public Vector2 Position;
            public Vector2 Size;
            public float FontSize;

            public LabelLayout(float x, float y, float width, float height, float fontSize)
            {
                Position = new Vector2(x, y);
                Size = new Vector2(width, height);
                FontSize = fontSize;
            }
        }

        internal sealed class NutChance
        {
            public PlantType Type;
            public float Weight;

            public NutChance(PlantType type, float weight)
            {
                Type = type;
                Weight = weight;
            }
        }

        internal sealed class Shape
        {
            public Vector2Int[] Cells;
            public float RotationCenter;
            public bool Rotates;
            public Vector2Int[][] Kicks;

            public Shape(Vector2Int[] cells, float rotationCenter, bool rotates, Vector2Int[][] kicks)
            {
                Cells = cells;
                RotationCenter = rotationCenter;
                Rotates = rotates;
                Kicks = kicks;
            }
        }

        public const int columns = 10;
        public const int rows = 12;
        public const int hiddenRows = 4;
        public const int totalRows = rows + hiddenRows;
        public const int linesPerLevel = 10;
        public const int maxLockResets = 15;
        public const int cardSlots = 1;
        public const int startSun = 0;
        public const int sunPerPoint = 1;
        public const int victorySunCost = 10000;
        public const int softDropPoints = 1;
        public const int hardDropPoints = 2;
        public const int extraLineScore = 300;
        public const int cherryRadius = 1;
        public const int doomRadius = 2;
        public const int cherrySound = 40;
        public const int fireSound = 42;
        public const int iceSoundMin = 104;
        public const int iceSoundMax = 106;
        public const int ghostSortOrder = -1000;
        public const int redBorderSortOrder = -500;
        public const int plantSortOrder = 1000;
        public const int buttonFontSize = 22;

        public const float initialFallInterval = 0.8f;
        public const float fallIntervalMultiplier = 0.85f;
        public const float minimumFallInterval = 0.2f;
        public const float lockDelay = 0.5f;
        public const float normalClearDelay = 0.25f;
        public const float chainClearDelay = 0.15f;
        public const float softDropInterval = 0.035f;
        public const float horizontalRepeatDelay = 0.16f;
        public const float horizontalRepeatInterval = 0.055f;
        public const float freezeDuration = 5f;
        public const float clearFeedbackTime = 1.2f;
        public const float shakeDuration = 0.15f;
        public const float cellBorderWidth = 0.045f;
        public const float redBorderWidth = 0.18f;
        public const float ghostInset = 0.08f;
        public const float ghostBorderWidth = 0.025f;
        public const float fallAnimationBase = 0.12f;
        public const float fallAnimationDistanceFactor = 0.055f;
        public const float fallAnimationMin = 0.16f;
        public const float fallAnimationMax = 0.38f;
        public const float fallAnimationPower = 2f;
        public const float fallbackAxisOffset = 0.4f;
        public const float cameraHorizontalOffset = 0.18f;
        public const float cameraBoardWidthFraction = 0.62f;
        public const float cameraBottomPaddingRows = 1f;
        public const float cameraTopPaddingRows = 2.5f;
        public const float previewOutlineWidth = 1f;

        public const SceneType scene = SceneType.SuperDay;
        public const MusicType music = MusicType.Loon;
        public const SoundType clearSound = SoundType.Diamond;
        public const SoundType insufficientSunSound = SoundType.Buzzer;
        public const ParticleType cherryParticle = ParticleType.BombCloud;
        public const ParticleType doomParticle = ParticleType.Doom;
        public const ParticleType fireParticle = ParticleType.Fire;
        public const ParticleType iceParticle = ParticleType.IceBallExplode;
        public const ParticleType clearParticle = ParticleType.ZumaSplat;

        public const KeyCode leftKey = KeyCode.LeftArrow;
        public const KeyCode leftAlternativeKey = KeyCode.A;
        public const KeyCode rightKey = KeyCode.RightArrow;
        public const KeyCode rightAlternativeKey = KeyCode.D;
        public const KeyCode rotateKey = KeyCode.R;
        public const KeyCode softDropKey = KeyCode.DownArrow;
        public const KeyCode softDropAlternativeKey = KeyCode.S;
        public const KeyCode hardDropKey = KeyCode.Space;

        public static readonly Vector2Int[][] NormalKicks = new Vector2Int[][]
        {
            new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(-1, 1), new Vector2Int(0, -2), new Vector2Int(-1, -2) },
            new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(0, 2), new Vector2Int(1, 2) },
            new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(0, -2), new Vector2Int(1, -2) },
            new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(-1, -1), new Vector2Int(0, 2), new Vector2Int(-1, 2) },
        };

        public static readonly Vector2Int[][] LineKicks = new Vector2Int[][]
        {
            new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(-2, 0), new Vector2Int(1, 0), new Vector2Int(-2, -1), new Vector2Int(1, 2) },
            new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(2, 0), new Vector2Int(-1, 2), new Vector2Int(2, -1) },
            new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(2, 0), new Vector2Int(-1, 0), new Vector2Int(2, 1), new Vector2Int(-1, -2) },
            new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-2, 0), new Vector2Int(1, -2), new Vector2Int(-2, 1) },
        };

        internal static readonly Shape[] Shapes = new Shape[]
        {
            // I
            new Shape(new Vector2Int[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(3, 1) }, 1.5f, true, LineKicks),
            // O
            new Shape(new Vector2Int[] { new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 2), new Vector2Int(2, 2) }, 1.5f, false, NormalKicks),
            // T
            new Shape(new Vector2Int[] { new Vector2Int(1, 2), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) }, 1f, true, NormalKicks),
            // S
            new Shape(new Vector2Int[] { new Vector2Int(1, 2), new Vector2Int(2, 2), new Vector2Int(0, 1), new Vector2Int(1, 1) }, 1f, true, NormalKicks),
            // Z
            new Shape(new Vector2Int[] { new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(1, 1), new Vector2Int(2, 1) }, 1f, true, NormalKicks),
            // J
            new Shape(new Vector2Int[] { new Vector2Int(0, 2), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) }, 1f, true, NormalKicks),
            // L
            new Shape(new Vector2Int[] { new Vector2Int(2, 2), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) }, 1f, true, NormalKicks),
        };

        internal static readonly NutChance[] NutChances = new NutChance[]
        {
            new NutChance(PlantType.WallNut, 170f),
            new NutChance(PlantType.CherryNut, 15f),
            new NutChance(PlantType.DoomNut, 10f),
            new NutChance(PlantType.IceNut, 5f),
            new NutChance(PlantType.FireNut, 5f),
        };

        public static readonly int[] LineScores = new int[] { 0, 100, 300, 500, 800 };

        internal static readonly Color PanelBackgroundColor = new Color(0.48f, 0.27f, 0.12f, 0.55f);
        internal static readonly Color CellFillColor = new Color(0.95f, 0.8f, 0.5f, 0.15f);
        internal static readonly Color CellBorderColor = new Color(0.95f, 0.8f, 0.5f, 0.4f);
        internal static readonly Color PrimaryTextColor = new Color(1f, 0.94f, 0.81f, 1f);
        internal static readonly Color AccentTextColor = new Color(1f, 0.85f, 0.45f, 1f);
        internal static readonly Color MutedTextColor = new Color(0.83f, 0.77f, 0.65f, 1f);
        internal static readonly Color ButtonColor = new Color(0.4f, 0.24f, 0.1f, 0.95f);
        internal static readonly Vector2 HudSize = new Vector2(300f, 510f);
        internal static readonly Vector2 HudOffset = new Vector2(0.61f, 0.5f);

        internal static readonly LabelLayout TitleLayout = new LabelLayout(20f, -18f, 270f, 40f, 26f);
        internal static readonly LabelLayout StatusLayout = new LabelLayout(20f, -68f, 270f, 100f, 23f);
        internal static readonly LabelLayout NextLabelLayout = new LabelLayout(20f, -180f, 130f, 28f, 20f);
        internal static readonly LabelLayout FeedbackLayout = new LabelLayout(20f, -286f, 260f, 30f, 22f);
        internal static readonly LabelLayout ControlsLayout = new LabelLayout(20f, -456f, 280f, 54f, 17f);

        internal static readonly Rect LeftButtonRect = new Rect(20f, -324f, 84f, 60f);
        internal static readonly Rect RightButtonRect = new Rect(112f, -324f, 84f, 60f);
        internal static readonly Rect RotateButtonRect = new Rect(204f, -324f, 84f, 60f);
        internal static readonly Rect SoftDropButtonRect = new Rect(20f, -392f, 84f, 60f);
        internal static readonly Rect HardDropButtonRect = new Rect(112f, -392f, 176f, 60f);
    }
}
