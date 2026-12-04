using UnityEngine;
using NewPVZ.Game.BoardInput;

namespace NewPVZ
{
    public class Shovel : InGameTool
    {
        public RectTransform shovel;

        public override KeyCode FastKey => KeyCode.Alpha1;
        public override RectTransform Icon => shovel;
        internal override InputType ToolInputType => InputType.Shovel;
    }
}
