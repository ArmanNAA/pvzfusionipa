namespace AdvBuffData
{
    public class Shooting_系统Max : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)0x3367;

        public override string Description => "系统-我来当策划：检测到系统崩溃，是否重启系统？";

        public override void OnSelect(Board board)
        {
            base.OnSelect(board);
            bool developer = GameAPP.developerMode;
            InGameText.Instance?.ShowText(
                developer
                    ? "...叮？系统重启成功？发现异常！\n【/Kill @e[type=zombie]】\n已消灭入侵病毒！系统已为您发放补偿，请查看屏幕左下角的按钮"
                    : "系统重启成功！可通过左下角的按钮查看场上的植物。",
                10f,
                -400f);
            InGameUI.Instance?.CreateLeftButton(developer ? "想要什么自己填" : "查看场上植物",
                _ => Core.RightMenu.RightMenu.ShowAll());
        }
    }
}
