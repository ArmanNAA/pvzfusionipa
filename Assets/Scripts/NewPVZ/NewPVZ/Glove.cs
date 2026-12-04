using UnityEngine;
using NewPVZ.Game.BoardInput;

namespace NewPVZ
{
    public sealed class Glove : InGameTool
    {
        [SerializeField] private RectTransform icon;
        [Min(0f)]
        [SerializeField] private float maxCooldown = 10f;

        public override KeyCode FastKey => KeyCode.Alpha2;
        public override RectTransform Icon => icon;
        public override float MaxCooldown => maxCooldown;
        internal override InputType ToolInputType => InputType.Glove;
    }
}
