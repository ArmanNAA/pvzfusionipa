namespace AdvBuffData
{
    public class Shooting_系统1 : BaseBuff<AdvBuff>
    {
        public static bool active;

        public override AdvBuff BuffType => (AdvBuff)0x3364;

        public override string Description => "护航-系统：检测到主角光环，是否开启系统？";

        public override void OnSelect(Board board)
        {
            base.OnSelect(board);
            active = true;
            InGameText.Instance?.ShowText(
                "叮！新手礼包已就位！获得天赋：词条大爆发！\n抽取词条时，有1%概率触发词条大爆发，将本次抽取的词条全部升级为最高品质",
                10f,
                -400f);
        }

        public override void OnRemoved(Board board)
        {
            active = false;
            base.OnRemoved(board);
        }
    }
}
