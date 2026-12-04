using GameLevel.RogueShooting;

namespace AdvBuffData
{
    public class Shooting_系统3 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)0x3366;

        public override string Description => "护航-系统：检测到系统被僵王博士入侵了，立即将你的幸运设置为-250";

        public override void OnSelect(Board board)
        {
            base.OnSelect(board);
            if (ShootingManager.Instance != null)
            {
                ShootingManager.Instance.Lucky = ShootingManager.Instance.minLucky;
            }
        }
    }
}
