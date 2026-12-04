namespace AdvBuffData
{
    public class Shooting_慎行1 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)0x3360;
        public override string Description => "规矩-慎行：每一波僵尸刷新时，不会刷新在第1路";
    }
}
