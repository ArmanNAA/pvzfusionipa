using System.Collections.Generic;
using UnityEngine;

namespace GameLevel
{
    public abstract class TravelAdvantureStrongBase : TravelAdvantureLevelData
    {
        public override int MaxWave => 20;
        public override SceneType SceneType => (SceneType)6;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)9, (ZombieType)16,
            (ZombieType)24, (ZombieType)35, (ZombieType)39, (ZombieType)104
        };

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board != null)
            {
                board.boardTag.enableAllTravelPlant = true;
                board.theSun = 500;
            }
        }
    }

    public sealed class TravelAdv_UltimateGatling : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateGatling; public TravelAdv_UltimateGatling() { } }
    public sealed class TravelAdv_UltimateTorch : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateTorch; public TravelAdv_UltimateTorch() { } }
    public sealed class TravelAdv_UltimateChomper : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateChomper; public TravelAdv_UltimateChomper() { } }
    public sealed class TravelAdv_UltimateFume : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateFume; public override SceneType SceneType => (SceneType)7; public TravelAdv_UltimateFume() { } }
    public sealed class TravelAdv_UltimateStar : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateStar; public TravelAdv_UltimateStar() { } }
    public sealed class TravelAdv_UltimateGloom : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateGloom; public override SceneType SceneType => (SceneType)7; public TravelAdv_UltimateGloom() { } }
    public sealed class TravelAdv_UltimateMelon : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateMelon; public override SceneType SceneType => (SceneType)10; public TravelAdv_UltimateMelon() { } }
    public sealed class TravelAdv_UltimateCannon : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateCannon; public TravelAdv_UltimateCannon() { } }
    public sealed class TravelAdv_UltimateTallNut : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateTallNut; public TravelAdv_UltimateTallNut() { } }
    public sealed class TravelAdv_UltimateHypno : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateHypno; public override SceneType SceneType => (SceneType)7; public TravelAdv_UltimateHypno() { } }
    public sealed class TravelAdv_UltimateBigGatling : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateBigGatling; public TravelAdv_UltimateBigGatling() { } }
    public sealed class TravelAdv_UltimateCabbage : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateCabbage; public override SceneType SceneType => (SceneType)10; public TravelAdv_UltimateCabbage() { } }
    public sealed class TravelAdv_UltimatePumpkin : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimatePumpkin; public TravelAdv_UltimatePumpkin() { } }
    public sealed class TravelAdv_UltimateSpring : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateSpring; public TravelAdv_UltimateSpring() { } }
    public sealed class TravelAdv_UltimateKelp : TravelAdvantureStrongBase
    {
        protected override TravelAdvanture Level => TravelAdvanture.UltimateKelp;
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)17, (ZombieType)19, (ZombieType)14, (ZombieType)24, (ZombieType)35 };
        public TravelAdv_UltimateKelp() { }
    }
    public sealed class TravelAdv_UltimateCorn : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateCorn; public override SceneType SceneType => (SceneType)10; public TravelAdv_UltimateCorn() { } }
    public sealed class TravelAdv_UltimateSpruce : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateSpruce; public override SceneType SceneType => (SceneType)18; public TravelAdv_UltimateSpruce() { } }
    public sealed class TravelAdv_UltimateBigChomper : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateBigChomper; public TravelAdv_UltimateBigChomper() { } }
    public sealed class TravelAdv_UltimateExplodeCannon : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateExplodeCannon; public TravelAdv_UltimateExplodeCannon() { } }
    public sealed class TravelAdv_UltimateSunflower : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateSunflower; public TravelAdv_UltimateSunflower() { } }
    public sealed class TravelAdv_UltimateWinterMelon : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateWinterMelon; public override SceneType SceneType => (SceneType)10; public TravelAdv_UltimateWinterMelon() { } }
    public sealed class TravelAdv_UltimateCattail : TravelAdvantureStrongBase
    {
        protected override TravelAdvanture Level => TravelAdvanture.UltimateCattail;
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)17, (ZombieType)19, (ZombieType)14, (ZombieType)24, (ZombieType)35 };
        public TravelAdv_UltimateCattail() { }
    }
    public sealed class TravelAdv_UltimateSeaShroom : TravelAdvantureStrongBase
    {
        protected override TravelAdvanture Level => TravelAdvanture.UltimateSeaShroom;
        public override SceneType SceneType => (SceneType)3;
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)17, (ZombieType)19, (ZombieType)14, (ZombieType)24, (ZombieType)35 };
        public TravelAdv_UltimateSeaShroom() { }
    }
    public sealed class TravelAdv_UltimateJalapeno : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateJalapeno; public TravelAdv_UltimateJalapeno() { } }
    public sealed class TravelAdv_UltimateLanternSplit : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateLanternSplit; public override SceneType SceneType => (SceneType)7; public TravelAdv_UltimateLanternSplit() { } }
    public sealed class TravelAdv_UltimateHelmetGatling : TravelAdvantureStrongBase { protected override TravelAdvanture Level => TravelAdvanture.UltimateHelmetGatling; public TravelAdv_UltimateHelmetGatling() { } }
}
