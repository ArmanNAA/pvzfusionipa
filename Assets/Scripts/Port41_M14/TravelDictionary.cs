using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;


public static class TravelDictionary
{
    public static Dictionary<ZombieType, TravelPackage> travelPackages = new Dictionary<ZombieType, TravelPackage>();
    public static Dictionary<TravelUnlocks, PlantType> UnlockToPlant = new Dictionary<TravelUnlocks, PlantType>();
    public static Dictionary<PlantType, TravelUnlocks> PlantToUnlock = new Dictionary<PlantType, TravelUnlocks>();
    public static readonly Dictionary<PlantType, ValueTuple<Nullable<PlantType>, object, object, bool>> PlantInfo = new Dictionary<PlantType, ValueTuple<Nullable<PlantType>, object, object, bool>>
    {
        { (PlantType)900, ((PlantType)917, (object)(AdvBuff)0, (object)(AdvBuff)1, false) },
        { (PlantType)907, ((PlantType)930, (object)(AdvBuff)2, (object)(AdvBuff)3, false) },
        { (PlantType)905, ((PlantType)968, (object)(AdvBuff)4, (object)(AdvBuff)5, false) },
        { (PlantType)906, ((PlantType)931, (object)(AdvBuff)6, (object)(AdvBuff)7, false) },
        { (PlantType)919, ((PlantType)962, (object)(AdvBuff)9, (object)(AdvBuff)8, false) },
        { (PlantType)908, ((PlantType)929, (object)(AdvBuff)10, (object)(AdvBuff)11, false) },
        { (PlantType)936, ((PlantType)950, (object)(AdvBuff)12, (object)(AdvBuff)13, false) },
        { (PlantType)916, ((PlantType)923, (object)(AdvBuff)15, (object)(AdvBuff)14, false) },
        { (PlantType)926, ((PlantType)973, (object)(AdvBuff)17, (object)(AdvBuff)16, false) },
        { (PlantType)928, ((PlantType)938, (object)(AdvBuff)18, (object)(AdvBuff)19, false) },
        { (PlantType)932, ((PlantType)982, (object)(AdvBuff)21, (object)(AdvBuff)20, false) },
        { (PlantType)937, ((PlantType)975, (object)(AdvBuff)23, (object)(AdvBuff)22, false) },
        { (PlantType)942, ((PlantType)961, (object)(AdvBuff)24, (object)(AdvBuff)25, false) },
        { (PlantType)944, ((PlantType)974, (object)(AdvBuff)27, (object)(AdvBuff)26, false) },
        { (PlantType)956, ((PlantType)983, (object)(AdvBuff)28, (object)(AdvBuff)29, false) },
        { (PlantType)959, ((PlantType)965, (object)(AdvBuff)30, (object)(AdvBuff)31, false) },
        { (PlantType)970, ((PlantType)978, (object)(AdvBuff)32, (object)(AdvBuff)33, false) },
        { (PlantType)935, ((PlantType)976, (object)(AdvBuff)34, (object)(AdvBuff)35, false) },
        { (PlantType)979, ((PlantType)5005, (object)(AdvBuff)36, (object)(AdvBuff)37, false) },
        { (PlantType)992, ((PlantType)995, (object)(AdvBuff)38, (object)(AdvBuff)39, false) },
        { (PlantType)993, ((PlantType)994, (object)(AdvBuff)40, (object)(AdvBuff)41, false) },
        { (PlantType)998, (null, (object)(AdvBuff)42, (object)(AdvBuff)43, false) },
        { (PlantType)5001, (null, (object)(AdvBuff)44, (object)(AdvBuff)45, false) },
        { (PlantType)5002, (null, (object)(AdvBuff)46, (object)(AdvBuff)47, false) },
        { (PlantType)5008, (null, (object)(AdvBuff)48, (object)(AdvBuff)49, false) },
        { PlantType.BigDoomNut, (PlantType.LongDoomCaltrop, AdvBuff.蓄势一击, AdvBuff.越滚越大, false) },
        { (PlantType)971, ((PlantType)972, (object)(AdvBuff)2, (object)(AdvBuff)3, false) },
        { (PlantType)963, ((PlantType)969, (object)(AdvBuff)4, (object)(AdvBuff)5, false) },
        { (PlantType)999, ((PlantType)5000, (object)(AdvBuff)8, (object)(AdvBuff)9, false) },
        { (PlantType)987, ((PlantType)988, (object)(AdvBuff)10, (object)(AdvBuff)11, false) },
        { (PlantType)5006, ((PlantType)5007, (object)(AdvBuff)18, (object)(AdvBuff)19, false) },
        { (PlantType)901, ((PlantType)939, (object)(UltiBuff)2, (object)(UltiBuff)3, true) },
        { (PlantType)902, ((PlantType)948, (object)(UltiBuff)6, (object)(UltiBuff)7, true) },
        { (PlantType)903, ((PlantType)921, (object)(UltiBuff)0, (object)(UltiBuff)1, true) },
        { (PlantType)904, ((PlantType)933, (object)(UltiBuff)4, (object)(UltiBuff)5, true) },
        { (PlantType)909, ((PlantType)920, (object)(UltiBuff)8, (object)(UltiBuff)9, true) },
        { (PlantType)910, ((PlantType)949, (object)(UltiBuff)10, (object)(UltiBuff)11, true) },
        { (PlantType)914, ((PlantType)952, (object)(UltiBuff)12, (object)(UltiBuff)13, true) },
        { (PlantType)915, ((PlantType)964, (object)(UltiBuff)14, (object)(UltiBuff)15, true) },
        { (PlantType)913, ((PlantType)925, (object)(UltiBuff)16, (object)(UltiBuff)17, true) },
        { (PlantType)924, ((PlantType)967, (object)(UltiBuff)18, (object)(UltiBuff)19, true) },
        { (PlantType)927, ((PlantType)946, (object)(UltiBuff)20, (object)(UltiBuff)21, true) },
        { (PlantType)934, ((PlantType)955, (object)(UltiBuff)22, (object)(UltiBuff)23, true) },
        { (PlantType)911, ((PlantType)922, (object)(UltiBuff)24, (object)(UltiBuff)25, true) },
        { (PlantType)940, ((PlantType)991, (object)(UltiBuff)26, (object)(UltiBuff)27, true) },
        { (PlantType)941, ((PlantType)5003, (object)(UltiBuff)28, (object)(UltiBuff)29, true) },
        { (PlantType)943, ((PlantType)945, (object)(UltiBuff)30, (object)(UltiBuff)31, true) },
        { (PlantType)947, ((PlantType)980, (object)(UltiBuff)32, (object)(UltiBuff)33, true) },
        { (PlantType)951, (null, (object)(UltiBuff)34, (object)(UltiBuff)35, true) },
        { (PlantType)953, ((PlantType)966, (object)(UltiBuff)36, (object)(UltiBuff)37, true) },
        { (PlantType)954, (null, (object)(UltiBuff)38, (object)(UltiBuff)39, true) },
        { (PlantType)957, ((PlantType)981, (object)(UltiBuff)40, (object)(UltiBuff)41, true) },
        { (PlantType)958, ((PlantType)996, (object)(UltiBuff)42, (object)(UltiBuff)43, true) },
        { (PlantType)960, (null, (object)(UltiBuff)44, (object)(UltiBuff)45, true) },
        { (PlantType)977, ((PlantType)990, (object)(UltiBuff)46, (object)(UltiBuff)47, true) },
        { (PlantType)984, ((PlantType)989, (object)(UltiBuff)48, (object)(UltiBuff)49, true) },
        { (PlantType)985, ((PlantType)986, (object)(UltiBuff)50, (object)(UltiBuff)51, true) },
        { (PlantType)997, (null, (object)(UltiBuff)52, (object)(UltiBuff)53, true) },
        { (PlantType)5004, (null, (object)(UltiBuff)54, (object)(UltiBuff)55, true) },
    };
    public static readonly Dictionary<TravelDebuff, ValueTuple<string, ZombieType>> debuffData = new Dictionary<TravelDebuff, ValueTuple<string, ZombieType>>
    {
        { (TravelDebuff)0, ("势不可挡：\n◆樱桃机枪读报僵尸愤怒的时候会无视植物\n◇未选取时，究极Z教授获得1份备用报纸", (ZombieType)203) },
        { (TravelDebuff)1, ("怒不可遏：\n◆樱桃机枪读报僵尸免疫绝大多数状态异常\n◇未选取时，究极Z教授获得1份备用报纸", (ZombieType)203) },
        { (TravelDebuff)2, ("伤情恶化：被黑橄榄高坚果僵尸攻击的植物在1秒内无法回血", (ZombieType)204) },
        { (TravelDebuff)3, ("深度创伤：被黑橄榄高坚果僵尸攻击的植物在1秒内受到的伤害x3", (ZombieType)204) },
        { (TravelDebuff)4, ("激流勇进：超级机械海豚的移动速度翻倍", (ZombieType)200) },
        { (TravelDebuff)5, ("复合装甲：超级机械海豚获得50%伤害减免", (ZombieType)200) },
        { (TravelDebuff)6, ("防风引擎升级：基洛夫飞艇免疫三叶草效果，且飞行速度加快", (ZombieType)205) },
        { (TravelDebuff)7, ("钢铁蜂群：基洛夫飞艇召唤的迷你基洛夫血量×50", (ZombieType)205) },
        { (TravelDebuff)8, ("在劫难逃：小丑跳跳王死亡时一定爆炸，且蓄力时间降低90%；小丑爆破王炸弹伤害+500", (ZombieType)209) },
        { (TravelDebuff)9, ("连环爆炸：被玩偶匣爆炸影响的小丑类僵尸会变成小丑跳跳王；小丑爆破王炸弹伤害+500", (ZombieType)209) },
        { (TravelDebuff)10, ("饱和投射：\n◆超级三叉戟僵尸、冰封三叉戟僵尸攻击额外散射两发\n◇未选取时，究极渊海三叉戟额外携带一列随从", (ZombieType)202) },
        { (TravelDebuff)11, ("轨迹多端：\n◆超级三叉戟僵尸将依次投射最近、血量最高、血量最低的植物\n◇未选取时，究极渊海三叉戟额外携带一列随从", (ZombieType)202) },
        { (TravelDebuff)12, ("迅捷恶魔：舞王指挥官能召唤白色撑杆舞王", (ZombieType)207) },
        { (TravelDebuff)13, ("幽灵舞步：舞王指挥官的滑步会无视植物阻挡", (ZombieType)207) },
        { (TravelDebuff)14, ("煞气爆发：千年尸王死亡时的爆炸会造成物理伤害", (ZombieType)208) },
        { (TravelDebuff)15, ("猛鬼追魂：千年尸王的冲刺间隔降低，且攻击力大幅增加", (ZombieType)208) },
        { (TravelDebuff)16, ("锋雨无阻：三叉戟冲车免疫绝大多数控制，且投掷数量x5", (ZombieType)216) },
        { (TravelDebuff)17, ("先箭之明：三叉戟冲车会提前攻击", (ZombieType)216) },
        { (TravelDebuff)18, ("巡游车队：每轮都会出现舞王冰车，且死亡时额外召唤一个舞王指挥官", (ZombieType)201) },
        { (TravelDebuff)19, ("风驰电掣：舞王冰车的移动速度大幅增加", (ZombieType)201) },
        { (TravelDebuff)20, ("进阶空降：蹦极僵尸获得90%减伤，且有概率在第四列或更右侧空投究极僵尸", (ZombieType)45) },
        { (TravelDebuff)21, ("不屈：阿尔法僵尸小队能无限次从濒死中复苏", (ZombieType)226) },
        { (TravelDebuff)22, ("远距离锁定：镭射幽浮的激光将攻击范围内最远处的植物", (ZombieType)236) },
        { (TravelDebuff)23, ("范围打击：镭射幽浮的能量光束的吸引范围扩大到3x3", (ZombieType)236) },
        { (TravelDebuff)24, ("武艺贯通：特种武装巨人会整合四种外表对应的特殊能力", (ZombieType)233) },
        { (TravelDebuff)25, ("震地呼唤：特种武装巨人锤击会生成外表对应的武装小鬼僵尸", (ZombieType)233) },
        { (TravelDebuff)26, ("应急装填：堡垒巨人填充三叉戟的速度x3", (ZombieType)240) },
        { (TravelDebuff)27, ("海神眷顾：堡垒巨人投掷三叉戟时回复10%韧性的血量", (ZombieType)240) },
        { (TravelDebuff)28, ("缓冲保护：僵尸受到的前50次伤害降低至1", (ZombieType)210) },
        { (TravelDebuff)29, ("受击保护：僵尸前100次受伤后，在0.2秒内免疫不高于上次受伤值的伤害", (ZombieType)210) },
        { (TravelDebuff)30, ("结群：黑橄榄巨象一次出场3只", (ZombieType)254) },
        { (TravelDebuff)31, ("拱卫：每只黑橄榄巨象在场时，都会使全体领袖僵尸获得100点护甲", (ZombieType)254) },
        { (TravelDebuff)32, ("防雪镀层：机枪黑橄榄兵车免疫冻结与黄油定身", (ZombieType)255) },
        { (TravelDebuff)33, ("驰援突进：机枪黑橄榄兵车将迅速进场，但速度会逐渐降低", (ZombieType)255) },
        { (TravelDebuff)34, ("先声夺魁：黑橄榄武士及武士团长出场时立即翻滚一次", (ZombieType)256) },
        { (TravelDebuff)35, ("乘胜追击：黑橄榄武士及武士团长翻滚后，攻击力翻倍", (ZombieType)256) },
        { (TravelDebuff)36, ("死亡行军：机枪黑橄榄僵尸移动时会无视植物", (ZombieType)225) },
        { (TravelDebuff)37, ("帅令加身：机枪黑橄榄僵尸将发射诅咒铁豌豆", (ZombieType)225) },
        { (TravelDebuff)38, ("恶贯满盈：黑袍小丑王施加的诅咒量翻倍，且投掷6秒后重新获得诅咒玩偶匣", (ZombieType)253) },
        { (TravelDebuff)39, ("大变活尸：黑袍小丑王的投掷物不会被保护伞弹走，且落地时召唤一个黑袍小丑王", (ZombieType)253) },
        { (TravelDebuff)40, ("铁蹄荡川：黑橄榄骑兵僵尸冲锋结束时，施加诅咒的范围扩大至3×3", (ZombieType)251) },
        { (TravelDebuff)41, ("紧追不放：碾压类僵尸的碾压被抵抗时，受到的强制击退量减半", (ZombieType)251) },
        { (TravelDebuff)1000, ("黯淡无光：令你的阳光数归零", (ZombieType)0) },
        { (TravelDebuff)1001, ("分文不剩：令你的积分数归零", (ZombieType)0) },
        { (TravelDebuff)1002, ("承载上限：你的植物数量不能超过120", (ZombieType)0) },
        { (TravelDebuff)1003, ("荒疫浩劫：你的每株植物有1/3概率会立即死亡", (ZombieType)0) },
        { (TravelDebuff)1004, ("强尸健体：僵尸每轮的韧性成长倍率由20%增加至30%", (ZombieType)0) },
        { (TravelDebuff)1005, ("阴魂不散：僵尸死亡时有1/3概率满血复活", (ZombieType)0) },
        { (TravelDebuff)1006, ("百鬼夜行：每一波出现的僵尸数量最大值增加到100", (ZombieType)0) },
        { (TravelDebuff)1007, ("精英部队：每一轮出现的僵尸数量上限减半，但所有僵尸血量、攻击力x2", (ZombieType)0) },
        { (TravelDebuff)1008, ("重症难题：植物受到的治疗量和护盾量减半", (ZombieType)0) },
        { (TravelDebuff)1009, ("永久创伤：植物受到伤害后，会扣除伤害量10%的韧性，最多扣到基础韧性的40%（每轮刷新）", (ZombieType)0) },
        { (TravelDebuff)1010, ("经济危机：植物卡牌的价格x3", (ZombieType)0) },
        { (TravelDebuff)1011, ("急行军：第一波僵尸刷新时间降低至5秒，僵尸刷新间隔降低至15秒", (ZombieType)0) },
        { (TravelDebuff)1012, ("荆枝易折：植物方受到的伤害x1.5", (ZombieType)0) },
        { (TravelDebuff)1013, ("强化统领：领袖僵尸获得30%血量和速度加成", (ZombieType)0) },
        { (TravelDebuff)1014, ("虎狼之师：非领袖僵尸获得30%血量和速度加成", (ZombieType)0) },
        { (TravelDebuff)1015, ("重装空袭：飞行僵尸获得100%血量加成", (ZombieType)0) },
        { (TravelDebuff)1016, ("株连草芥：植物被击杀时，对3x3范围植物造成等同于自身韧性的伤害", (ZombieType)0) },
        { (TravelDebuff)1017, ("普适性威胁：非究极类僵尸获得100%血量和伤害加成，50%速度加成", (ZombieType)0) },
        { (TravelDebuff)1018, ("内讯不达：植物显血功能将被禁用", (ZombieType)0) },
        { (TravelDebuff)1019, ("敌情不明：僵尸显血功能将被禁用", (ZombieType)0) },
        { (TravelDebuff)2000, ("<nobr>强敌-特战金铠：</nobr>\n特种黄金巨人将会出现", (ZombieType)241) },
        { (TravelDebuff)2001, ("<nobr>强敌-末日裁决：</nobr>\n毁灭机枪读报僵尸将会出现", (ZombieType)242) },
        { (TravelDebuff)2002, ("<nobr>强敌-幽浮诅咒：</nobr>\n特种机械飞碟将会出现", (ZombieType)245) },
        { (TravelDebuff)2003, ("<nobr>强敌-准心锁定：</nobr>\n阿尔法狙击手将会出现", (ZombieType)246) },
        { (TravelDebuff)2004, ("<nobr>强敌-横扫千军：</nobr>\n机枪黑橄榄骑兵团长将会出现", (ZombieType)252) },
        { (TravelDebuff)2005, ("<nobr>强敌-旗展千军：</nobr>\n黑橄榄高坚果武士团长将会出现", (ZombieType)257) },
        { (TravelDebuff)2006, ("<nobr>强敌-冰河覆疆：</nobr>\n冰封三叉戟僵尸将会出现", (ZombieType)262) },
        { (TravelDebuff)3000, ("<nobr>危机-玄铠护军：</nobr>\n究极黑曜石巨人将会出现", (ZombieType)212) },
        { (TravelDebuff)3001, ("御驾亲征：黑曜石巨人死亡时会召唤僵王博士", (ZombieType)212) },
        { (TravelDebuff)3002, ("<nobr>危机-鬼影王座：</nobr>\n究极小鬼国王将会出现", (ZombieType)234) },
        { (TravelDebuff)3003, ("国王特权：究极小鬼国王闪避伤害时回复500点生命值", (ZombieType)234) },
        { (TravelDebuff)3004, ("<nobr>危机-巡演终站：</nobr>\n究极舞台巡演车将会出现", (ZombieType)222) },
        { (TravelDebuff)3005, ("合金舞台：究极舞台巡演车获得50%减伤", (ZombieType)222) },
        { (TravelDebuff)3006, ("<nobr>危机-将旗招展：</nobr>\n究极黑橄榄将军将会出现", (ZombieType)220) },
        { (TravelDebuff)3007, ("战意激增：究极黑橄榄将军的成长速度翻倍", (ZombieType)220) },
        { (TravelDebuff)3008, ("<nobr>危机-怒海狂涛：</nobr>\n究极渊海三叉戟将会出现", (ZombieType)218) },
        { (TravelDebuff)3010, ("<nobr>危机-铁幕推进：</nobr>\n究极机械保龄球将会出现", (ZombieType)219) },
        { (TravelDebuff)3012, ("<nobr>危机-乌云压境：</nobr>\n究极鱼型裂空机甲将会出现", (ZombieType)221) },
        { (TravelDebuff)3014, ("<nobr>危机-紧急授课：</nobr>\n究极Z教授将会出现", (ZombieType)223) },
        { (TravelDebuff)3016, ("<nobr>危机-惊魂派对：</nobr>\n究极玩偶匣皇后将会出现", (ZombieType)224) },
        { (TravelDebuff)3018, ("<nobr>危机-军团集结：</nobr>\n究极阿尔法小队将会出现", (ZombieType)243) },
        { (TravelDebuff)3020, ("<nobr>危机-铁骑纵横：</nobr>\n究极黑橄榄大帅将会出现", (ZombieType)229) },
        { (TravelDebuff)3021, ("血镰绽放：究极黑橄榄大帅落马后，会将战马化为镰刀，大幅增强自身能力", (ZombieType)229) },
        { (TravelDebuff)3022, ("<nobr>危机-不朽缚灵：</nobr>\n究极万年不化骨将会出现", (ZombieType)244) },
        { (TravelDebuff)3024, ("<nobr>危机-巨鲸之怒：</nobr>\n究极古鲸骑士将会出现", (ZombieType)249) },
        { (TravelDebuff)3026, ("<nobr>危机-世纪之花：</nobr>\n究极僵尸火红莲将会出现", (ZombieType)259) },
        { (TravelDebuff)4000, ("<nobr>领袖特质-禁卫：</nobr>\n究极黑曜石巨人在场时额外为全场僵尸提供400点护甲", (ZombieType)212) },
        { (TravelDebuff)4001, ("<nobr>领袖特质-王座：</nobr>\n究极小鬼国王在场时额外为全场僵尸提供400点护甲", (ZombieType)234) },
        { (TravelDebuff)4002, ("<nobr>领袖特质-将旗：</nobr>\n究极黑橄榄将军在场时额外为全场僵尸提供400点护甲", (ZombieType)220) },
        { (TravelDebuff)4003, ("<nobr>领袖特质-巨星：</nobr>\n究极舞台巡演车在场时额外为全场僵尸提供400点护甲", (ZombieType)222) },
        { (TravelDebuff)4004, ("<nobr>领袖特质-大帅：</nobr>\n究极黑橄榄大帅在场时额外为全场僵尸提供400点护甲", (ZombieType)229) },
        { (TravelDebuff)5000, ("忍无可忍：僵尸被同一种控制异常连续停止行动5秒后，在3秒内免疫任何控制异常", (ZombieType)0) },
        { (TravelDebuff)5001, ("战争激励：僵尸方每行动3秒，获得100%攻击力加成，攻击力上限100万", (ZombieType)0) },
        { (TravelDebuff)5002, ("适应之力：僵尸每次受到高于100（减伤后）的伤害时，获得1点护甲,最多获得1000", (ZombieType)0) },
        { (TravelDebuff)5003, ("格挡反击：僵尸闪避时对附近植物造成100%反伤，冷却3秒", (ZombieType)0) },
        { (TravelDebuff)5004, ("灾辙咒印：僵尸的碾压伤害会对植物施加[1%×(植物血量+韧性)/2]的诅咒层数", (ZombieType)0) },
    };
    public static HashSet<PlantType> SpPlants = new HashSet<PlantType>
    {
        (PlantType)971, (PlantType)963, (PlantType)999, (PlantType)987, (PlantType)5006
    };
    public static readonly HashSet<AdvBuff> CurseBuffs = new HashSet<AdvBuff>
    {
        (AdvBuff)5000, (AdvBuff)5003, (AdvBuff)5001, (AdvBuff)5002, (AdvBuff)5004
    };
    public static readonly HashSet<AdvBuff> RandomBuffs = new HashSet<AdvBuff>
    {
        (AdvBuff)10000, (AdvBuff)10001, (AdvBuff)10002, (AdvBuff)10003, (AdvBuff)10004, (AdvBuff)10005, (AdvBuff)10006, (AdvBuff)10007, (AdvBuff)10008, (AdvBuff)10009, (AdvBuff)10010, (AdvBuff)10011, (AdvBuff)10012, (AdvBuff)10013, (AdvBuff)10014, (AdvBuff)10015, (AdvBuff)10016, (AdvBuff)10017, (AdvBuff)10018, (AdvBuff)10019
    };
    public static Dictionary<AdvBuff, string> advancedBuffsText = new Dictionary<AdvBuff, string>
    {
        { (AdvBuff)0, "撒豆成兵：\n<nobr>◆解锁<color=red>魅后菇</color></nobr>\n◆<color=red>魅帝菇</color>：召唤间隔从30秒降至10秒\n◆<color=red>魅后菇</color>：共享以上效果" },
        { (AdvBuff)1, "精兵强将：\n◆<color=red>魅帝菇</color>：能召唤发怒的樱桃机枪读报僵尸、机枪黑橄榄僵尸、黑橄榄高坚果僵尸、特种武装巨人\n◆<color=red>魅后菇</color>：能召唤发怒的樱桃机枪读报僵尸" },
        { (AdvBuff)2, "枕戈待旦：\n<nobr>◆解锁<color=red>毁灭机枪胆小菇</color></nobr>\n◆<color=red>毁灭菇机枪射手</color>：发射大型子弹后不会休息\n◆<color=red>毁灭机枪胆小菇</color>：共享以上效果\n◆进阶形态共享以上效果" },
        { (AdvBuff)3, "核能威慑：\n◆<color=red>毁灭菇机枪射手</color>：每第4发就能发射大型子弹\n◆<color=red>毁灭机枪胆小菇</color>：共享以上效果\n◆进阶形态共享以上效果" },
        { (AdvBuff)4, "妙手回春：\n◆<color=red>阳光帝果</color>：点击消耗的阳光降低至200\n◆<color=red>火焰帝果</color>：回血量翻倍\n◆进阶形态共享以上效果" },
        { (AdvBuff)5, "无关痛痒：\n<nobr>◆解锁<color=red>火焰帝果</color></nobr>\n◆<color=red>阳光帝果</color>：固定受伤降低至10点\n◆<color=red>火焰帝果</color>：点击消耗的血量降低至200\n◆进阶形态共享以上效果" },
        { (AdvBuff)6, "尸愁之路：\n<nobr>◆解锁<color=red>玄钢地刺坚果</color></nobr>\n◆<color=red>玄钢地刺王</color>：攻击伤害×5\n◆<color=red>玄钢地刺坚果</color>：啃咬反伤×5" },
        { (AdvBuff)7, "百炼成钢：\n◆<color=red>玄钢地刺王</color>：受伤降低95%\n◆<color=red>玄钢地刺坚果</color>：共享以上效果" },
        { (AdvBuff)8, "百步穿杨：\n<nobr>◆解锁<color=red>飞火三线射手</color></nobr>\n◆<color=red>浴火三线射手</color>：子弹能无限穿透，并造成等量红温爆炸伤害\n◆<color=red>飞火三线射手</color>：共享以上效果\n◆进阶形态共享以上效果" },
        { (AdvBuff)9, "怒火攻心：\n火焰豌豆类子弹会施加红温状态。红温增伤幅度+100%" },
        { (AdvBuff)10, "势如破竹：\n◆<color=red>寒冰机枪小喷菇</color>：子弹能无限穿透，横向子弹前5次命中时会上下斜向分裂\n◆<color=red>阳光机枪小喷菇</color>：共享以上效果\n◆进阶形态共享以上效果" },
        { (AdvBuff)11, "冻彻心扉：\n<nobr>◆解锁<color=red>阳光机枪小喷菇</color></nobr>\n◆<color=red>寒冰机枪小喷菇</color>：子弹对处于冻结或免疫寒冷的单位造成的伤害再×3\n◆进阶形态共享以上效果" },
        { (AdvBuff)12, "多多益善：\n金花盆的升级消耗最多为8000金钱" },
        { (AdvBuff)13, "等价交换：\n超过持有上限的金钱会按照2:1的比例转化为阳光" },
        { (AdvBuff)14, "人工智能：\n<nobr>◆解锁<color=red>红宝石伞</color></nobr>\n◆<color=red>绿宝石伞</color>：僵尸靠近时会免费释放大招\n◆<color=red>红宝石伞</color>：共享以上效果" },
        { (AdvBuff)15, "弹射起步：\n<color=red>绿宝石伞</color>：对投手子弹的伤害增幅从100%增加到300%" },
        { (AdvBuff)16, "我是梦珞：\n◆<color=red>魔法猫尾草</color>：魔法浮游炮伤害×3\n◆<color=red>魔法兔耳葱</color>：协助召唤的浮游炮会发射60发子弹" },
        { (AdvBuff)17, "我也是梦珞：\n<nobr>◆解锁<color=red>魔法兔耳葱</color></nobr>\n◆<color=red>魔法猫尾草</color>：追踪子弹伤害×5\n◆<color=red>魔法兔耳葱</color>：魔法闪电伤害×3" },
        { (AdvBuff)18, "可控核聚变：\n<nobr>◆解锁<color=red>贪欲菇</color></nobr>\n◆所有毁灭菇爆炸不留坑洞" },
        { (AdvBuff)19, "自爆兵工厂：\n◆<color=red>幻灭菇</color>：召唤的巨人锤击时，会流失血量以召唤能产生毁灭自爆的小鬼僵尸\n◆<color=red>贪欲菇</color>：击杀被诅咒的领袖获得的总积分增加1000\n◆<color=red>究极幻灭菇</color>：共享基础形态效果，且黑曜石小鬼的自爆会无视减伤" },
        { (AdvBuff)20, "大富翁：\n◆<color=red>摇钱三线树桩</color>：每持有1000金钱，使增幅的攻击载体的伤害增加1%\n◆<color=red>摇钱三线路灯花</color>：共享以上效果" },
        { (AdvBuff)21, "好运连连：\n<nobr>◆解锁<color=red>摇钱三线路灯花</color></nobr>\n◆<color=red>摇钱三线树桩</color>：钱币子弹能造成火焰豌豆一样的溅射伤害" },
        { (AdvBuff)22, "量子护盾：\n<nobr>◆解锁<color=red>寒晶仙萤伞</color></nobr>\n◆<color=red>流光仙萤伞</color>：能量上限和回能速度大幅增加，治疗频率翻倍\n◆<color=red>寒晶仙萤伞</color>：各阶段伤害会提升至最高4倍" },
        { (AdvBuff)23, "高能射线：\n◆<color=red>流光仙萤伞</color>：激光伤害、爆炸伤害及频率大幅提升\n◆<color=red>寒晶仙萤伞</color>：聚焦阶段的光束会施加1秒冻结" },
        { (AdvBuff)24, "枪枪爆头：\n◆<color=red>铁豆小队</color>：狙击爆头频率的期望提升至5秒1次\n◆<color=red>铁豆突击队</color>：伤害x3" },
        { (AdvBuff)25, "开炮：\n<nobr>◆解锁<color=red>铁豆突击队</color></nobr>\n◆<color=red>铁豆小队</color>：防空炮的击退幅度翻倍，伤害x3\n◆<color=red>铁豆突击队</color>：伤害x3" },
        { (AdvBuff)26, "电磁涡轮：\n<nobr>◆解锁<color=red>磁力菇后</color></nobr>\n◆<color=red>磁力菇王</color>：铁器吸取半径翻倍\n◆<color=red>磁力菇后</color>：铁器生产时间减半" },
        { (AdvBuff)27, "万磁王：\n◆<color=red>磁力菇王</color>：一次能吸3个铁器，对黑橄榄、三叉戟橄榄的辐射伤害×3\n◆<color=red>磁力菇后</color>：对磁力植物的治疗量×3，额外生产的铁器数量上限提升" },
        { (AdvBuff)28, "罪恶之力：\n<nobr>◆解锁<color=red>死神土豆雷</color></nobr>\n◆<color=red>死神大嘴花</color>：杀死植物后一定掉落卡牌\n◆<color=red>死神土豆雷</color>：共享以上效果" },
        { (AdvBuff)29, "深度定制：\n◆<color=red>死神大嘴花</color>：召唤的巫毒虚影的伤害转移比例×2\n◆<color=red>死神土豆雷</color>：共享以上效果" },
        { (AdvBuff)30, "核能射线：\n◆<color=red>核爆樱桃</color>：核能辐射区域的持续时间增加3秒\n◆<color=red>核爆窝瓜</color>：共享以上效果" },
        { (AdvBuff)31, "链式反应：\n<nobr>◆解锁<color=red>核爆窝瓜</color></nobr>\n◆爆炸樱桃、毁灭菇子弹及其变种子弹击中僵尸时有小概率变成12倍伤害的核能爆破子弹" },
        { (AdvBuff)32, "尸稠之路：\n<nobr>◆解锁<color=red>窝油帝盆</color></nobr>\n◆<color=red>窝油帝刺</color>：攻击的定身时间x3\n◆<color=red>窝油帝盆</color>：共享以上效果" },
        { (AdvBuff)33, "滑滑梯：\n◆<color=red>窝油帝刺</color>：使接触的僵尸持续向右滑动\n◆<color=red>窝油帝盆</color>：本格的玉米投手类植物必定投出特殊子弹" },
        { (AdvBuff)34, "磁力护盾：\n◆<color=red>多功能南瓜</color>：出场时，使磁力系统中的植物获得磁力计数30倍的护盾\n◆<color=red>多功能杨桃</color>：出场时，使磁力系统中的植物拥有磁力计数0.5%的攻击力加成" },
        { (AdvBuff)35, "磁能科技：\n◆<color=red>多功能南瓜</color>：被计入磁力植物数量时，额外计入一次\n◆<color=red>多功能杨桃</color>：共享以上效果" },
        { (AdvBuff)36, "爆裂连珠：\n<nobr>◆解锁<color=red>烈焰盘龙盆</color></nobr>\n◆<color=red>烈焰竹龙</color>：吐息的爆炸频率翻倍\n◆<color=red>烈焰盘龙盆</color>：提供的速度加成时间翻倍" },
        { (AdvBuff)37, "烈火锋芒：\n◆<color=red>烈焰竹龙</color>：一轮吐息中，每命中一个僵尸，下一段伤害增加1%，最高增加400%\n◆<color=red>烈焰盘龙盆</color>：每4秒会释放樱桃炸弹和火爆辣椒效果" },
        { (AdvBuff)38, "悬冰百丈：\n<nobr>◆解锁<color=red>寂灭寒冰菇</color></nobr>\n◆<color=red>冷寂寒冰菇</color>：额外计入100层极寒之力\n◆<color=red>寂灭寒冰菇</color>：攻击力+100%" },
        { (AdvBuff)39, "冰封千里：\n◆<color=red>冷寂寒冰菇</color>：索敌半径翻倍\n◆<color=red>寂灭寒冰菇</color>：协同攻击间隔减半" },
        { (AdvBuff)40, "泳池派对：\n<color=red>魔法猫娘（炫彩）</color>：炫彩魔法冷却时间减半，作用半径增加0.5格" },
        { (AdvBuff)41, "爱与记忆：\n<color=red>魔法猫娘（炫彩）</color>：炫彩魔法魅惑的僵尸，会在啃咬时追加30%无视减伤的伤害" },
        { (AdvBuff)42, "风蚀空旅：\n<color=red>风神三叶草</color>：施加的易伤效果翻倍，且会削减10点护甲" },
        { (AdvBuff)43, "飓风相生：\n<color=red>风神三叶草</color>：生成三叶草的速度提高到三秒一次" },
        { (AdvBuff)44, "举世无双：\n<color=red>魔法寒冰射手</color>：子弹每次弹射后，伤害额外增加10%\n魔力2级时，弹射次数×3" },
        { (AdvBuff)45, "聪明绝顶：\n<color=red>魔法寒冰射手</color>：子弹优先弹射韧性最高的BOSS类僵尸\n魔力2级时，被子弹弹射过的僵尸，受到的伤害增加10%" },
        { (AdvBuff)46, "自动化升级：\n<color=red>末影南瓜箱子</color>：能存储铁器掉落物，并优先对血量最低的超级机械坚果使用" },
        { (AdvBuff)47, "堆叠升级：\n所有南瓜箱子的单个槽位的堆叠上限翻倍" },
        { (AdvBuff)48, "窝爱砸：\n<color=red>磁能窝瓜坚果</color>：索敌范围变为一整行" },
        { (AdvBuff)49, "窝爱吸：\n<color=red>磁能窝瓜坚果</color>：吸附30发子弹后才会攻击" },
        { (AdvBuff)1000, "至极手速：植物手套挪动植物不再消耗冷却；僵尸手套冷却-10秒，能且优先移动领袖僵尸" },
        { (AdvBuff)1001, "全息制冷：卡牌冷却减半" },
        { (AdvBuff)1002, "熠熠生辉：每个阳光的价值等级+1。5→15→25→50→75" },
        { (AdvBuff)1003, "极速战备：手套的冷却速度翻倍，僵尸手套能且优先移动领袖僵尸" },
        { (AdvBuff)1004, "复制中心：模仿者冷却时间降低至50秒" },
        { (AdvBuff)1005, "运斤如风：锤子冷却降低为6秒" },
        { (AdvBuff)1006, "全副武装：游戏过程中可以在背包选择你的植物" },
        { (AdvBuff)1007, "致命一击：僵尸受到超过1800的伤害（减伤后）时额外受到1800伤害" },
        { (AdvBuff)1008, "强力打击：植物的攻击力+20%" },
        { (AdvBuff)1009, "精准打击：僵尸受到的伤害+20%" },
        { (AdvBuff)1010, "合理投资：旅行词条刷新次数+3" },
        { (AdvBuff)1023, "落袋为安：积分获取效率增加120%，但减少当前轮数×10%" },
        { (AdvBuff)1011, "极致之冰：僵尸受到冻结的时间增加25%，寒冷减速幅度增加10%" },
        { (AdvBuff)1012, "聚光盆：使阳光上限增加5万，再获得3000阳光，然后使当前阳光翻倍" },
        { (AdvBuff)1013, "真正的樱桃炸弹：植物方的樱桃爆炸伤害不会低于1800，范围扩大且造成灰烬伤害" },
        { (AdvBuff)1014, "拆分：植物手套原地点击已选取的植物时，会花费500阳光将其按融合路线拆解成卡牌，冷却20秒" },
        { (AdvBuff)1015, "连连看：两株相同植物位于邻行同列时获得50%攻击力加成和50%减伤" },
        { (AdvBuff)1016, "肉身成圣：魅惑僵尸获得500%啃咬伤害加成和80%减伤" },
        { (AdvBuff)1017, "斗转星移：所有的流星冷却缩短为原来的1/2，且场上每多一个究极杨桃大帝则提升300基础伤害" },
        { (AdvBuff)1018, "灯火通明：为全场提供4点光照等级" },
        { (AdvBuff)1019, "强心针：植物受到治疗后，3秒内每秒回复5%韧性的血量，此效果期间不会重复触发" },
        { (AdvBuff)1020, "高效恢复：植物获得20%治疗加成" },
        { (AdvBuff)1021, "魔力升级：魔法寒冰射手魔力提升为1级" },
        { (AdvBuff)1022, "<color=#800080>魔力升级</color>：魔法寒冰射手魔力提升为2级" },
        { (AdvBuff)1024, "力大砖飞：植物方的爆炸樱桃伤害增加2倍" },
        { (AdvBuff)1025, "菌脉相生：大喷菇或曾哥类植物攻击时，使全场同种植物获得持续10秒的3%伤害加成，可叠加" },
        { (AdvBuff)1026, "三尺之寒：僵尸解除冻结时受到10%韧性的伤害；每累计被叠加20点冻结值，受到0.1%韧性的伤害" },
        { (AdvBuff)2000, "【<nobr>真正的毁灭菇</nobr>】：毁灭菇子弹会在命中时释放毁灭菇爆炸（不留坑洞）" },
        { (AdvBuff)2001, "【排山倒海】：一种种一列" },
        { (AdvBuff)2002, "【升级】：可以在查看词条界面<color=#FF7400>升级</color>1个强究词条：\n众星之力、蒜毒骤发、狂战士、蓄能帆\n※使用后可再次获取" },
        { (AdvBuff)2003, "【绝对力量】：当本类型植物造成的总伤害为全场最高时，每次攻击额外造成30%原伤害的真实伤害" },
        { (AdvBuff)2004, "【爽快射击】：植物射击50次后（投手需要的次数减半），接下来的1秒内获得无限射速" },
        { (AdvBuff)2005, "【生命偷取】：植物获得1%生命偷取，作用于全场血量百分比最低的植物" },
        { (AdvBuff)2006, "【过载】：僵尸一段时间没有受到攻击后，下次受到的伤害大幅增加" },
        { (AdvBuff)2007, "【腐化】：僵尸每次受到伤害后，其此后受到的伤害+5%" },
        { (AdvBuff)2008, "【净化】：可以在查看词条界面消除1个非领袖僵尸词条\n※使用后可再次获取" },
        { (AdvBuff)2009, "【定时炸弹】：魅惑僵尸死亡时会产生爆炸，对附近僵尸造成自身1.5倍韧性的伤害" },
        { (AdvBuff)2010, "【动量同调】：植物每拥有1%攻速加成，就获得1%攻击力加成" },
        { (AdvBuff)3000, "<color=#800080>【我是传奇】</color>：\n<color=red>究极樱桃战神</color>和<color=red>究极黑曜石高坚果</color>同时在场时：前者不再有血量上限，后者额外获得90%减伤\n<color=red>究极毒蒜战神、究极黑曜石土豆坚果</color>共享以上效果" },
        { (AdvBuff)3001, "<color=#800080>【星神合一】</color>：\n场上<color=red>究极杨桃大帝</color>和<color=red>究极太阳神卷心菜</color>数量均不小于6时：前者的子弹将如后者般金光闪闪；后者召唤的太阳恒存；且二者会合力召唤太阳神流星" },
        { (AdvBuff)3002, "<color=#800080>【火力全开】</color>：\n<color=red>究极樱桃射手</color>攻击时上下两行会有爆炸樱桃子弹协同射击；<color=red>究极火爆窝炬</color>的辣椒火焰将附带樱桃爆炸的属性；爆炸樱桃子弹会促进且按前者数量增伤后者的火焰" },
        { (AdvBuff)3003, "<color=#800080>【星月护符】</color>：\n场上<color=red>究极杨桃大帝</color>和<color=red>究极月亮神卷心菜</color>数量均不小于6时：前者的子弹会额外伤害场上韧性最高的僵尸；后者会大量提升全场光照，且召唤的月亮恒存" },
        { (AdvBuff)3004, "<color=#800080>【永寂新星】</color>：\n<color=red>究极冰神西瓜</color>的星云的子弹伤害x6，且会生成黑洞扭曲；<color=red>究极超时空玉米</color>一定投出究极黑洞；究极黑洞坍缩时会引爆所有黑洞扭曲以增加自身坍缩伤害" },
        { (AdvBuff)3005, "<color=#800080>【力量会给予希望】</color>：\n手套抓取<color=red>究极火焰帝果</color>给予<color=red>究极爆破加农炮</color>时，全场的后者会进行连携攻击，每8发炮弹形成一颗爆破陨石降落，对全场僵尸造成毁灭性打击" },
        { (AdvBuff)3006, "<color=#800080>【无限火力】</color>：\n<color=red>究极浮空樱桃射手</color>与<color=red>究极毁灭胆小菇</color>协同攻击时，发射的子弹数会疯狂增长。停止攻击后该增幅会逐渐衰减" },
        { (AdvBuff)3007, "<color=#800080>【超新星爆发】</color>：\n<color=red>究极流光射手</color>可为任意行的<color=red>究极路灯花</color>输送光能。后者光能较高时进入超频攻击状态，最终在耀眼的光芒中爆发，对全场僵尸造成毁灭性打击" },
        { (AdvBuff)3008, "<color=#800080>【小小作战】</color>：\n<color=red>究极小投手</color>与<color=red>究极寒冰小喷菇</color>被密植在同一格时。前者的子弹会额外分裂一次；二者的普通子弹和特殊子弹将会获得对方子弹的部分特点" },
        { (AdvBuff)3009, "<color=#800080>【元素反应】</color>：\n<color=red>究极大喷菇</color>能生成黑曜石雪爪僵尸；<color=red>究极火神弹弹菇</color>主子弹额外分裂一个伤害受冰火植物数量增幅的黑曜石瓜；寒冷和红温状态相遇时会产生黑曜爆炸" },
        { (AdvBuff)3010, "<color=#800080>【星火燎原】</color>：\n<color=red>究极火爆星炬</color>释放一行辣椒火焰升级为每行释放；<color=red>究极浴火射手、究极飞火射手</color>的子弹被前者影响后会分裂为每行各一发" },
        { (AdvBuff)4000, "【缩小射线】：迷你黑曜石巨人将会随同作战。大范围锤击会损伤植物并暂时提供90%减伤，且以此增加对僵尸的威力。与原型领袖共场时，锤击频率提升。本系列词条只会生效一个" },
        { (AdvBuff)4001, "【缩小射线】：迷你黑橄榄将军将会随同作战。在血量比例最低的植物处摇旗，使附近植物回复血量、僵尸受伤增加。与原型领袖共场时，将提供回血改为提供护盾。本系列词条只会生效一个" },
        { (AdvBuff)4002, "【缩小射线】：迷你雪原女皇将会随同作战。每3秒甩出雪球和小冰锥，伤害随场上寒冷与冻结的僵尸数量增加。与原型领袖共场时，发射的小冰锥无限穿透。本系列词条只会生效一个" },
        { (AdvBuff)4003, "【缩小射线】：迷你玩偶匣皇后将会随同作战。每15秒随机触发一种：召唤小丑王僵尸、向前方扔出大量玩偶匣炸弹、在每个僵尸脚下引发玩偶匣爆炸。本系列词条只会生效一个" },
        { (AdvBuff)4004, "【缩小射线】：迷你渊海三叉戟将会随同作战。每5秒向前方投出三叉戟，在穿刺及爆炸时伤害僵尸。与原型领袖共场时，每10秒在每行投出4个三叉戟。本系列词条只会生效一个" },
        { (AdvBuff)4005, "【缩小射线】：迷你黑橄榄大帅将会随同作战。快速发射小铁豆。每20秒召唤一列迷你战马冲杀僵尸并生成巫毒虚影。与原型领袖共场时，召唤战马所需时间减半。本系列词条只会生效一个" },
        { (AdvBuff)4006, "【缩小射线】：迷你小鬼国王将会随同作战。每10秒将一定数量的僵尸转化为鸡骑士或鸡快艇。与原型领袖共场时，转化数量上限翻倍。本系列词条只会生效一个" },
        { (AdvBuff)4007, "【缩小射线】：迷你鱼型裂空机甲将会随同作战。使植物方飞艇炸弹伤害增加。每1.5秒发射炮弹，每3次在每行发射。与原型领袖共场时，自身攻速翻倍。本系列词条只会生效一个" },
        { (AdvBuff)4008, "【缩小射线】：迷你Z教授将会随同作战。增强植物方樱桃爆炸伤害。受到樱桃爆炸时发怒6秒：立即教化10个僵尸并使究极樱桃射手倾泻子弹，期间教化10个离场的僵尸。本系列词条只会生效一个" },
        { (AdvBuff)5000, "【巨人杀手】：boss僵尸受到的伤害+100%" },
        { (AdvBuff)5001, "【诅咒之力】：每拥有一个僵尸词条，植物攻击力+5%" },
        { (AdvBuff)5002, "【诸神黄昏】：获得究极剑仙杨桃的使用权限" },
        { (AdvBuff)5003, "【倒反天罡】：究极系列植物的攻击与韧性减少90%，其他植物的攻击与韧性增加39倍，速度增加2倍" },
        { (AdvBuff)5004, "【贪婪诅咒】：植物卡牌不再消耗冷却，但阳光消耗x15且每次使用后损失当前阳光的一半" },
        { (AdvBuff)6007, "烈焰扩散：火爆辣椒效果改为1秒内释放10次原本1/3倍伤害的辣椒火焰" },
        { (AdvBuff)7000, "<color=#800080>【SP进化】</color>：\n<nobr>解锁<color=red>究极毁灭菇射手</color>\n毁灭菇机枪射手+毁灭菇</nobr>\n<nobr>解锁<color=red>究极毁灭胆小菇</color>\n毁灭机枪胆小菇+毁灭菇</nobr>\n继承原转换配方" },
        { (AdvBuff)7001, "<color=#800080>【SP进化】</color>：\n<nobr>解锁<color=red>究极阳光帝果</color>\n阳光帝果+坚果</nobr>\n<nobr>解锁<color=red>究极火焰帝果</color>\n火焰帝果+坚果</nobr>\n继承原转换配方" },
        { (AdvBuff)7002, "<color=#800080>【SP进化】</color>：\n<nobr>解锁<color=red>究极浴火射手</color>\n浴火三线射手+火爆辣椒</nobr>\n<nobr>解锁<color=red>究极飞火射手</color></nobr>\n继承原转换配方" },
        { (AdvBuff)7003, "<color=#800080>【SP进化】</color>：\n<nobr>解锁<color=red>究极寒冰小喷菇</color>\n寒冰机枪小喷菇+豌豆射手</nobr>\n<nobr>解锁<color=red>究极阳光小喷菇</color>\n阳光机枪小喷菇+豌豆射手</nobr>\n继承原转换配方" },
        { (AdvBuff)7004, "<color=#800080>【SP进化】</color>：\n<nobr>解锁<color=red>究极幻灭菇</color>\n幻灭菇+毁灭菇</nobr>\n<nobr>解锁<color=red>究极贪欲菇</color>\n贪欲菇+毁灭菇</nobr>\n继承原转换配方" },
        { (AdvBuff)11000, "关卡特性：手推车冷却降低至3秒" },
        { (AdvBuff)11001, "关卡特性：究极海蘑菇出场自带旅行10轮层数" },
        { (AdvBuff)11002, "关卡特性：植物全部都变成问号" },
        { AdvBuff.Shooting_爆炸保护, "爆炸保护：僵尸方的小丑爆炸伤害降低至1000" },
        { (AdvBuff)12000, "质变-火海：火神的子弹命中地面时也会生成火海，命中僵尸最多额外分裂2次" },
        { (AdvBuff)12001, "质变-迸发：炮台在释放大招过程中额外释放4次火爆辣椒效果，每次造成50段伤害，每次伤害对敌方随机单体造成等同于炮台10000%攻击力的伤害" },
        { (AdvBuff)12002, "质变-神枪手：死神猎手每一发子弹都会造成爆头伤害" },
        { (AdvBuff)12003, "质变-爆破：三线土豆雷发射的子弹升级为爆破子弹" },
        { (AdvBuff)12004, "质变-毁灭：毁灭大嘴花攻击时没有吞噬僵尸也将释放爆炸，吞下则释放两次" },
        { (AdvBuff)12005, "质变-湮灭：究极忧郁菇死亡时释放100万的爆炸伤害" },
        { (AdvBuff)12006, "质变-光盾：流光伞会消耗能量击退3x3范围内的僵尸，普攻目标数x3" },
        { (AdvBuff)12007, "质变-引力：黑洞会吸引生命值低于50%的僵尸" },
        { (AdvBuff)12008, "质变-百步穿杨：浴火三线变为全线射手，子弹可无限穿透" },
        { (AdvBuff)12009, "质变-吞噬：巨嘴花吞咽后的吸引范围大幅增加" },
        { (AdvBuff)12010, "质变-湮灭之核：相邻的两束天网之间会定期释放迷你黑洞爆炸" },
        { (AdvBuff)12011, "质变-反弹：铁豆小队的狙击不再能爆头，但弹道触碰场地边缘后会反弹，反弹数为穿透数+2" },
        { (AdvBuff)12012, "质变-精英：魅帝菇召唤的僵尸强度大幅提高" },
        { (AdvBuff)12013, "质变-致密：超级黑橄榄机枪射手的大招会发射更强大的巨型子弹" },
        { (AdvBuff)12014, "质变-流血：被任意地刺王命中的僵尸会在2秒内持续损失相当于本次伤害400%的生命值" },
        { (AdvBuff)12015, "质变-大运：究极冬笋路障会跟随鼠标移动，速度可提高移动速度，且遇到僵尸后强制执行撞击" },
        { (AdvBuff)12016, "质变-拿来吧你：普通攻击叠加解读的概率翻倍。敌方目标进入战斗时，魔法寒冰射手对其施加3层“解读”。每一波开始时，对全场血量最高的僵尸施加100层“解读”，每层解读额外使本次伤害提高100%，僵尸死亡后，将剩余解读层数传递给其他僵尸" },
        { (AdvBuff)12017, "质变-谁劈了我的瓜：西瓜坚果发射的西瓜飞到最高点时会瞬间炸开，并分裂成若干个小西瓜扔向全场僵尸" },
        { (AdvBuff)12018, "质变-人人有份：金瓜大招额外给全场僵尸发射西瓜，且大招分裂数x2" },
        { (AdvBuff)12019, "质变-固甲摧锋：究极云杉发射的子弹额外附带当前护盾量0.6%的攻击力，最高不超过基础攻击力的300%" },
        { (AdvBuff)12020, "质变-饱和弹射：火菜炮索敌范围上下额外拓展1行，同时向所有目标发射子弹。若索敌目标数小于最大散射数，将剩余弹药平均分配给索敌目标。子弹飞行时间降低50%" },
        { (AdvBuff)12021, "质变-万剑归宗：究极剑仙杨桃每有2发大剑，每次攻击额外发射1发旋转小剑" },
        { (AdvBuff)12022, "质变-杀戮光环：磁力坚果发射的子弹可无限穿透，但存在时间降低为10秒" },
        { (AdvBuff)12023, "质变-烈火燎原：烈焰竹龙的吐息时额外在全场释放火爆辣椒效果" },
        { (AdvBuff)12024, "质变-虚无黑曜：究极黑曜石高坚果及其分身的碰撞体积大幅增加，且免疫boss碾压\n回血间隔15→10秒" },
        { (AdvBuff)12025, "质变-小鬼当家：魅惑黑曜石巨人砸击时会生成魅惑黑曜石小鬼僵尸" },
        { (AdvBuff)12026, "质变-激光炮：究极激光炮台发射不间断的激光射线" },
        { (AdvBuff)12027, "质变-勃然大怒：超级机枪忧郁菇每次攻击一定释放大招，但大招子弹数减半" },
        { (AdvBuff)12028, "质变-聚能弹道：极大幅度减小子弹发射偏转角度，大幅提高龙炎弹射程，龙炎弹耗能-2" },
        { (AdvBuff)12029, "质变-九龙至尊：龙炎弹弹道数固定为9，小幅降低龙炎弹射程，龙炎弹伤害提高1300%" },
        { (AdvBuff)12030, "质变-冰天雪地：当一个僵尸被冰神西瓜直击命中10次后，释放寒冰冲击波，对附近僵尸造成大量伤害" },
        { (AdvBuff)12031, "质变-伙伴一起：伤害统一排名第一位的称为伙伴，小冰机每次攻击时，若伙伴为植物且存在于场上，则在伙伴位置额外释放一次攻击" },
        { (AdvBuff)12032, "质变-噬化万军：战神吞噬僵尸后，将在每行生成一只幻化战神僵尸为你作战" },
        { (AdvBuff)15000, "诅咒-壹肆叁柒：究极杨桃大帝的攻击间隔翻倍，在攻击1437次后反转诅咒，每轮攻击计入5次\n反转效果：发射的多功能子弹额外获得1437点基础伤害" },
        { (AdvBuff)15001, "祝福-壹肆叁柒：究极杨桃大帝发射的多功能子弹额外获得1437点基础伤害" },
        { (AdvBuff)15002, "诅咒-争强好胜：究极樱桃射手发射的子弹伤害降低50%，累计造成3亿伤害后反转诅咒\n反转效果：究极樱桃射手每次攻击，额外从屏幕左方发射若干樱桃子弹，攻击力等同于其他植物已造成伤害的0.0001%" },
        { (AdvBuff)15003, "祝福-争强好胜：究极樱桃射手每次攻击，额外从屏幕左方发射若干樱桃子弹，攻击力等同于其他植物已造成伤害的0.0001%" },
        { (AdvBuff)15004, "诅咒-见者有份：究极火菜炮每有一个目标，发射的子弹伤害降低1%，最低降低为原来的30%，累计通过此方式降低50000%后反转诅咒\n反转效果：究极火菜炮每有一个目标，发射的子弹伤害增加1%" },
        { (AdvBuff)15005, "祝福-见者有份：究极火菜炮每有一个目标，发射的子弹伤害增加1%" },
        { (AdvBuff)15006, "诅咒-千锤百炼：磁力坚果不再发射子弹，累计吸引5000发子弹后反转诅咒\n反转效果：每次攻击时，额外发射一颗已吸引子弹中数量最多的类型的子弹" },
        { (AdvBuff)15007, "祝福-千锤百炼：磁力坚果每次攻击时，额外发射一颗已吸引子弹中数量最多的类型的子弹" },
    };
    public static readonly Dictionary<UltiBuff, string> ultimateBuffsText = new Dictionary<UltiBuff, string>
    {
        { (UltiBuff)0, "嗜血如命：\n◆<nobr><color=red>究极樱桃战神</color></nobr>：回血量x3\n◆<nobr><color=red>究极毒蒜战神</color></nobr>：共享以上效果" },
        { (UltiBuff)1, "极速吞噬：\n◆<nobr><color=red>究极樱桃战神</color></nobr>：吞噬冷却降低为15秒\n◆<nobr><color=red>究极毒蒜战神</color></nobr>：共享以上效果" },
        { (UltiBuff)2, "樱击长空：\n◆<nobr><color=red>究极樱桃射手</color></nobr>：攻击力+200%\n◆<nobr><color=red>究极浮空樱桃射手</color></nobr>：共享以上效果" },
        { (UltiBuff)3, "快速填装：\n◆<nobr><color=red>究极樱桃射手</color></nobr>：攻击速度+100%\n◆<nobr><color=red>究极浮空樱桃射手</color></nobr>：共享以上效果" },
        { (UltiBuff)4, "凛风刺骨：\n◆<nobr><color=red>究极大喷菇</color></nobr>：烟雾炮子的伤害频率x3\n◆<nobr><color=red>究极仙人掌</color></nobr>：子弹命中后造成的伤害x3\n◆雪爪僵尸伤害x3" },
        { (UltiBuff)5, "涌潮之力：\n◆<nobr><color=red>究极大喷菇</color></nobr>：攻击时每秒获得20%速度加成，最高200%，停止攻击5秒后清除\n◆<nobr><color=red>究极仙人掌</color></nobr>：获得100%速度加成，且对空时魅惑概率至少为1%" },
        { (UltiBuff)6, "事半功倍：\n◆<nobr><color=red>究极火爆窝炬</color></nobr>：生产火爆植物所需的子弹数减半\n◆<nobr><color=red>究极火爆星炬</color></nobr>：共享以上效果" },
        { (UltiBuff)7, "窝红温了：\n◆<nobr><color=red>究极火爆窝炬</color></nobr>：生产对应火爆植物失败时将会直接释放火爆辣椒效果\n◆<nobr><color=red>究极火爆星炬</color></nobr>：共享以上效果" },
        { (UltiBuff)8, "流星雨：\n◆<nobr><color=red>究极杨桃大帝</color></nobr>：攻击间隔降低至0.5秒\n◆<nobr><color=red>究极五叶草</color></nobr>：对星星子弹的吸引范围和吸附容量大幅增加" },
        { (UltiBuff)9, "众星之力：\n◆<nobr><color=red>究极杨桃大帝</color></nobr>：子弹发射时伤害x2，伤害上限x10\n<color=#FF7400>升级</color>：上述效果变为子弹发射时伤害x3且无伤害上限\n◆<nobr><color=red>究极五叶草</color></nobr>：根据吸附的子弹种类数量，提高吸附效率和伤害增幅" },
        { (UltiBuff)10, "万籁俱寂：\n◆<nobr><color=red>究极忧郁菇</color></nobr>：亡语追加100万灰烬伤害\n◆<nobr><color=red>究极路灯花</color></nobr>：亡语提供的光照等级x3" },
        { (UltiBuff)11, "以暴制暴：\n◆<nobr><color=red>究极忧郁菇</color></nobr>：受到毁灭爆炸效果时获得持续10秒的10%速度加成，上限300%\n◆<nobr><color=red>究极路灯花</color></nobr>：伤害x3" },
        { (UltiBuff)12, "见者有份：\n◆<nobr><color=red>究极投手</color></nobr>：散射概率提升至100%\n◆<nobr><color=red>究极小投手</color></nobr>：共享以上效果" },
        { (UltiBuff)13, "蒜毒骤发：\n赋予蒜值会施加剧毒效果，且蒜值上限被突破时增加到120\n<color=#FF7400>升级</color>：蒜值上限被突破后不再有上限" },
        { (UltiBuff)14, "中心爆破：\n◆<nobr><color=red>究极冷寂加农炮</color></nobr>：主炮的中心点爆炸伤害x4\n◆<nobr><color=red>究极冷寂榴弹炮</color></nobr>：共享以上效果" },
        { (UltiBuff)15, "兵贵神速：\n◆<nobr><color=red>究极冷寂加农炮</color></nobr>：装填时间降为1/3倍\n◆<nobr><color=red>究极冷寂榴弹炮</color></nobr>：共享以上效果" },
        { (UltiBuff)16, "世纪之盾：\n◆<nobr><color=red>究极黑曜石高坚果</color></nobr>：韧性增加2倍\n◆<nobr><color=red>究极黑曜石土豆坚果</color></nobr>：共享以上效果" },
        { (UltiBuff)17, "两肋插刀：\n◆<nobr><color=red>究极黑曜石高坚果</color></nobr>：会为本格及左右两格植物承伤\n◆<nobr><color=red>究极黑曜石土豆坚果</color></nobr>：共享以上效果" },
        { (UltiBuff)18, "普度众生：\n◆<nobr><color=red>究极魅惑菇</color></nobr>：子弹的魅惑血量阈值提高到100%\n◆<nobr><color=red>究极魅惑南瓜</color></nobr>：对魅惑僵尸的伤害减半" },
        { (UltiBuff)19, "永动机：\n◆<nobr><color=red>究极魅惑菇</color></nobr>：可以手动消耗铁器解锁第3级充能，持续5分钟。充能不会低于2级\n◆<nobr><color=red>究极魅惑南瓜</color></nobr>：解锁第3级充能，充能不会低于2级" },
        { (UltiBuff)20, "阻冲之：\n◆<nobr><color=red>究极机枪炮台</color></nobr>：子弹和冷焰伤害x3\n◆<nobr><color=red>究极激光炮台</color></nobr>：激光伤害x3" },
        { (UltiBuff)21, "狂战士：\n◆<nobr><color=red>究极机枪炮台</color></nobr>：开大时返还5万能量\n<color=#FF7400>升级</color>：冷焰将附带原伤害20%的无视减伤的伤害\n◆<nobr><color=red>究极激光炮台</color></nobr>：随着血量逐渐降至500，防御力会提高\n<color=#FF7400>升级</color>：血量危急时，伤害x2" },
        { (UltiBuff)22, "金光闪闪：\n◆<nobr><color=red>究极太阳神卷心菜</color></nobr>：子弹发射时，消耗超过15000部分的阳光的1/200，伤害增加消耗阳光数的20倍\n◆<nobr><color=red>究极月亮神卷心菜</color></nobr>：子弹受到的光照等级增伤×3" },
        { (UltiBuff)23, "人造太阳：\n◆<nobr><color=red>究极太阳神卷心菜</color></nobr>：召唤的太阳伤害x3\n◆<nobr><color=red>究极月亮神卷心菜</color></nobr>：召唤的月亮治疗×3" },
        { (UltiBuff)24, "三位一体：\n◆<nobr><color=red>究极激光南瓜</color></nobr>：僚机数量增加至3个，激光无人机生成间隔减半\n◆<nobr><color=red>究极磁爆南瓜</color></nobr>：僚机增加至3个" },
        { (UltiBuff)25, "镭射激光：\n◆<nobr><color=red>究极激光南瓜</color></nobr>：僚机和激光无人机攻击力×3，曾被僚机命中的敌人，护甲值减少200\n◆<nobr><color=red>究极磁爆南瓜</color></nobr>：僚机自爆时，为范围内1名未被挂载的僵尸挂载半熟樱桃" },
        { (UltiBuff)26, "气定神闲：\n◆<nobr><color=red>究极火神弹弹菇</color></nobr>：蓄力收益和上限×3\n◆<nobr><color=red>究极火神黏黏菇</color></nobr>：共享以上效果" },
        { (UltiBuff)27, "僵尸试图在火海中游泳：\n◆<nobr><color=red>究极火神弹弹菇</color></nobr>：火海持续时间提升至5秒\n◆<nobr><color=red>究极火神黏黏菇</color></nobr>：子弹及其产生的火焰伤害×3" },
        { (UltiBuff)28, "厚积薄发：\n◆<nobr><color=red>究极贪欲水草</color></nobr>：每拥有1000积分，速度增加1%\n◆<nobr><color=red>究极贪欲盒草</color></nobr>：共享以上效果" },
        { (UltiBuff)29, "匣中惊喜：\n◆<nobr><color=red>究极贪欲水草</color></nobr>：自身卡牌有概率在种植惊喜礼盒或模仿者时掉落\n◆<nobr><color=red>究极贪欲盒草</color></nobr>：自身卡牌有概率在种植僵尸盲盒时掉落\n◆通过击败赏金状态的僵尸获得的积分翻倍" },
        { (UltiBuff)30, "无尽贪婪：\n◆<nobr><color=red>究极超时空玉米</color></nobr>：黑洞吸收子弹伤害的转化率提升至80%\n◆<nobr><color=red>究极超时空坚果</color></nobr>：开启黑洞时获得33%减伤" },
        { (UltiBuff)31, "万劫不复：\n◆<nobr><color=red>究极超时空玉米</color></nobr>：黑洞的持续时间翻倍，且每存在1秒，伤害增加2%\n◆<nobr><color=red>究极超时空坚果</color></nobr>：黑洞的持续时间翻倍" },
        { (UltiBuff)32, "延时飞刃：\n◆<nobr><color=red>究极云杉</color></nobr>：子弹的存在时间x3\n◆<nobr><color=red>究极冬笋路障</color></nobr>：受到的伤害降低至1/3" },
        { (UltiBuff)33, "生机永驻：\n◆<nobr><color=red>究极云杉</color></nobr>：治疗效果不再衰减\n◆<nobr><color=red>究极冬笋路障</color></nobr>：回血量和回盾量翻倍" },
        { (UltiBuff)34, "深渊巨口：\n<nobr><color=red>究极灯笼巨嘴花</color></nobr>：攻击范围增加" },
        { (UltiBuff)35, "光芒四射：\n<nobr><color=red>究极灯笼巨嘴花</color></nobr>：咀嚼期间为5x5范围提供2级光照" },
        { (UltiBuff)36, "爆米花：\n◆<nobr><color=red>究极爆破加农炮</color></nobr>：爆破爆米花伤害x3\n◆<nobr><color=red>究极爆破迫击炮</color></nobr>：爆破卷心菜伤害×3" },
        { (UltiBuff)37, "超载：\n◆<nobr><color=red>究极爆破加农炮</color></nobr>：炮弹击中樱桃炸弹或火爆辣椒时会释放威力巨大的核爆\n◆<nobr><color=red>究极爆破迫击炮</color></nobr>：攻击时有10%概率爆发炮口焰，并无上限投射子弹" },
        { (UltiBuff)38, "连锁反应：\n<nobr><color=red>究极向日葵</color></nobr>：赤阳子弹命中僵尸后会根据自身攻击力引爆周围子弹" },
        { (UltiBuff)39, "大容量：\n<nobr><color=red>究极向日葵</color></nobr>：存储能量上限x3，存储溢出后的阳光产量x3" },
        { (UltiBuff)40, "集中轰炸：\n◆<nobr><color=red>究极冰神西瓜</color></nobr>：召唤的星云命中效率大幅提高\n◆<nobr><color=red>究极冰神毁灭菇</color></nobr>：创建的传送门收束至一列，生成的时空冰流总数翻倍" },
        { (UltiBuff)41, "聚精会神：\n◆<nobr><color=red>究极冰神西瓜</color></nobr>：投掷子弹伤害×6，溅射范围减半\n◆boss和领袖僵尸在免疫传送状态时，仍会受到（传送状态时间）%血量的伤害" },
        { (UltiBuff)42, "炙热射线：\n◆<nobr><color=red>究极爆焱猫尾草</color></nobr>：射线的伤害频率×2\n◆<nobr><color=red>究极爆焱海蘑菇</color></nobr>：总充能提供的伤害加成x3" },
        { (UltiBuff)43, "三昧真火：\n◆<nobr><color=red>究极爆焱猫尾草</color></nobr>：子弹伤害×3\n◆<nobr><color=red>究极爆焱海蘑菇</color></nobr>：共享以上效果" },
        { (UltiBuff)44, "深海恐惧：\n<nobr><color=red>究极海妖菇</color></nobr>：眷族可以进行3次抓取，且每溺死一只僵尸，为本体提供10点充能" },
        { (UltiBuff)45, "群体出动：\n<nobr><color=red>究极海妖菇</color></nobr>：一次可以发射3个海蘑菇子弹" },
        { (UltiBuff)46, "斩将祭旗：\n◆<nobr><color=red>究极黑曜石辣椒菇</color></nobr>：每击杀1只领袖僵尸就恢复1层充能，充能上限提高到10层\n◆<nobr><color=red>究极黑曜石小辣椒菇</color></nobr>：共享以上效果" },
        { (UltiBuff)47, "黑曜护体：\n◆<nobr><color=red>究极黑曜石辣椒菇</color></nobr>：为植物回血时附带1秒无敌\n◆<nobr><color=red>究极黑曜石小辣椒菇</color></nobr>：共享以上效果" },
        { (UltiBuff)48, "蓄能帆：\n◆<nobr><color=red>究极流光射手</color></nobr>：所有植物的光能上限增加到2000\n<color=#FF7400>升级</color>：光能上限→10000\n◆<nobr><color=red>究极影蚀射手</color></nobr>：毒蚀子弹伤害半径+50%" },
        { (UltiBuff)49, "能源补偿：\n◆<nobr><color=red>究极流光射手</color></nobr>：光能输送效率提高50%，对光能小于1000的目标额外提高250%\n◆<nobr><color=red>究极影蚀射手</color></nobr>：攻击时后脑勺额外发射2发子弹" },
        { (UltiBuff)50, "极速爆发：\n◆<nobr><color=red>究极黑橄榄机枪射手</color></nobr>：释放大招的概率x3。超级机枪射手大都共享此效果，且土豆超级机枪射手子弹变为爆破土豆\n◆<nobr><color=red>究极超时空狙击射手</color></nobr>：爆头后立即追加一次普通射击。锁定型狙击射手共享此效果" },
        { (UltiBuff)51, "精准射击：\n◆<nobr><color=red>究极黑橄榄机枪射手</color></nobr>：大招子弹伤害x2，散布收束。超级机枪射手大都共享此效果，超级机枪忧郁菇子弹可以追踪\n◆<nobr><color=red>究极超时空狙击射手</color></nobr>：爆头所需射击次数减半。锁定型狙击射手共享此效果" },
        { (UltiBuff)53, "冰淬火炼：\n<nobr><color=red>究极堡垒坚果</color></nobr>：淬炼伤害翻倍" },
        { (UltiBuff)54, "坚毅灵光：\n<nobr><color=red>究极小松炉</color></nobr>：精华落地时，可使植物的韧性增加基础值的0.2%（每轮刷新）" },
        { (UltiBuff)55, "生机翻涌：\n<nobr><color=red>究极小松炉</color></nobr>：精华提供的血量与护盾量翻倍，解冻数量提升至3株，且精华自动储备速度翻倍" },
    };
    public static readonly Dictionary<TravelUnlocks, string> unlocksText = new Dictionary<TravelUnlocks, string>
    {
        { (TravelUnlocks)0, "<nobr>解锁<color=red>究极樱桃战神</color>\n超级大嘴花+樱桃大嘴花</nobr>\n<nobr>解锁<color=red>究极毒蒜战神</color></nobr>\n樱桃炸弹←→大蒜" },
        { (TravelUnlocks)1, "<nobr>解锁<color=red>究极樱桃射手</color></nobr>\n樱桃机枪射手+超级樱桃射手\n<nobr>解锁<color=red>究极浮空樱桃射手</color></nobr>\n铲除←→三叶草" },
        { (TravelUnlocks)2, "<nobr>解锁<color=red>究极大喷菇</color>\n超级大喷菇+寒冰魅惑菇</nobr>\n<nobr>解锁<color=red>究极仙人掌</color></nobr>\n大喷菇←→仙人掌" },
        { (TravelUnlocks)3, "<nobr>解锁<color=red>究极火爆窝炬</color>\n超级火炬树桩+火爆窝瓜</nobr>\n<nobr>解锁<color=red>究极火爆星炬</color></nobr>\n窝瓜←→杨桃" },
        { (TravelUnlocks)4, "<nobr>解锁<color=red>究极杨桃大帝</color>\n超级杨桃+磁力仙人掌</nobr>\n<nobr>解锁<color=red>究极五叶草</color></nobr>\n杨桃←→三叶草" },
        { (TravelUnlocks)5, "<nobr>解锁<color=red>究极忧郁菇</color>\n超级大喷菇+寒冰忧郁菇</nobr>\n<nobr>解锁<color=red>究极路灯花</color></nobr>\n忧郁菇←→路灯花" },
        { (TravelUnlocks)6, "<nobr>解锁<color=red>究极投手</color>\n超级投手+蒜西瓜投手</nobr>\n<nobr>解锁<color=red>究极小投手</color></nobr>\n西瓜投手←→小喷菇" },
        { (TravelUnlocks)7, "<nobr>解锁<color=red>究极冷寂加农炮</color>\n寒冰加农炮+寒冰毁灭菇</nobr>\n<nobr>解锁<color=red>究极冷寂榴弹炮</color></nobr>\n玉米投手←→西瓜投手" },
        { (TravelUnlocks)8, "<nobr>解锁<color=red>究极黑曜石高坚果</color>\n寒冰高坚果+火焰高坚果</nobr>\n<nobr>解锁<color=red>究极黑曜石土豆坚果</color></nobr>\n高坚果←→土豆雷" },
        { (TravelUnlocks)9, "<nobr>解锁<color=red>究极魅惑菇</color>\n超级魅惑菇+魅惑磁力菇</nobr>\n<nobr>解锁<color=red>究极魅惑南瓜</color></nobr>\n铲除←→南瓜" },
        { (TravelUnlocks)10, "<nobr>解锁<color=red>究极机枪炮台</color></nobr>\n机枪豌豆炮台+黑曜石辣椒菇\n<nobr>解锁<color=red>究极激光炮台</color></nobr>\n豌豆射手←→狙击射手" },
        { (TravelUnlocks)11, "<nobr>解锁<color=red>究极太阳神卷心菜</color>\n阳光卷心菜+金卷心菜</nobr>\n<nobr>解锁<color=red>究极月亮神卷心菜</color></nobr>\n向日葵←→路灯花" },
        { (TravelUnlocks)12, "<nobr>解锁<color=red>究极激光南瓜</color>\n超级南瓜+磁力三叶草</nobr>\n<nobr>解锁<color=red>究极磁爆南瓜</color></nobr>\n仙人掌←→樱桃炸弹" },
        { (TravelUnlocks)13, "<nobr>解锁<color=red>究极火神弹弹菇</color>\n火瓜+橄榄大喷菇</nobr>\n<nobr>解锁<color=red>究极火神黏黏菇</color></nobr>\n<nobr>西瓜投手←→玉米投手</nobr>" },
        { (TravelUnlocks)14, "<nobr>解锁<color=red>究极贪欲水草</color>\n超级水草+双子金盏花</nobr>\n<nobr>解锁<color=red>究极贪欲盒草</color></nobr>\n惊喜礼盒←→僵尸盲盒" },
        { (TravelUnlocks)15, "<nobr>解锁<color=red>究极超时空玉米</color></nobr>\n玉米小投手×3+超时空玉米投手\n<nobr>解锁<color=red>究极超时空坚果</color></nobr>\n玉米投手←→坚果" },
        { (TravelUnlocks)16, "<nobr>解锁<color=red>究极云杉</color>\n超级云杉+莲花云杉</nobr>\n<nobr>解锁<color=red>究极冬笋路障</color></nobr>\n<nobr>云杉弓手←→冬笋路障</nobr>" },
        { (TravelUnlocks)17, "<nobr>解锁<color=red>究极灯笼巨嘴花</color>\n巨嘴花+灯笼大嘴花</nobr>" },
        { (TravelUnlocks)18, "<nobr>解锁<color=red>究极爆破加农炮</color>\n火焰加农炮+樱桃辣椒</nobr>\n<nobr>解锁<color=red>究极爆破迫击炮</color></nobr>\n玉米投手←→卷心菜投手" },
        { (TravelUnlocks)19, "<nobr>解锁<color=red>究极向日葵</color>\n火炬向日葵+金向日葵</nobr>" },
        { (TravelUnlocks)20, "<nobr>解锁<color=red>究极冰神西瓜</color>\n冰瓜+超时空西瓜投手</nobr>\n<nobr>解锁<color=red>究极冰神毁灭菇</color></nobr>\n西瓜投手←→毁灭菇" },
        { (TravelUnlocks)21, "<nobr>解锁<color=red>究极爆焱猫尾草</color>\n火焰猫尾草+樱桃辣椒</nobr>\n<nobr>解锁<color=red>究极爆焱海蘑菇</color></nobr>\n猫尾草←→海蘑菇" },
        { (TravelUnlocks)22, "<nobr>解锁<color=red>究极海妖菇</color>\n海妖菇+海蘑菇群</nobr>" },
        { (TravelUnlocks)23, "<nobr>解锁<color=red>究极黑曜石辣椒菇</color>\n黑曜石辣椒菇x2</nobr>\n<nobr>解锁<color=red>究极黑曜石小辣椒菇</color></nobr>\n融合洋芋←→小喷菇" },
        { (TravelUnlocks)24, "<nobr>解锁<color=red>究极流光射手   </color></nobr>\n流光中继射手+超时空豌豆射手\n<nobr>解锁<color=red>究极影蚀射手   </color></nobr>\n路灯花←→大蒜" },
        { (TravelUnlocks)25, "<nobr>解锁<color=red>究极黑橄榄机枪射手</color></nobr>\n橄榄机枪射手+铁桶豌豆射手\n<nobr>解锁<color=red>究极超时空狙击射手</color></nobr>\n橄榄帽←→时空碎片" },
        { (TravelUnlocks)26, "<nobr>解锁<color=red>究极堡垒坚果</color>\n堡垒坚果+黑曜石辣椒菇</nobr>" },
        { (TravelUnlocks)27, "<nobr>解锁<color=red>究极小松炉</color>\n超级小松炉+雪棘芦荟</nobr>" },
    };
    public static Dictionary<AdvBuff, PlantType> AdvBuffPlantPairs = new Dictionary<AdvBuff, PlantType>
    {
        { (AdvBuff)1018, (PlantType)20 },
        { (AdvBuff)1017, (PlantType)1104 },
        { (AdvBuff)1013, (PlantType)2 },
        { (AdvBuff)2000, (PlantType)11 },
        { (AdvBuff)1004, (PlantType)245 },
        { (AdvBuff)1011, (PlantType)10 },
        { (AdvBuff)1016, (PlantType)8 },
        { (AdvBuff)1012, (PlantType)1 },
        { (AdvBuff)1002, (PlantType)1033 },
        { (AdvBuff)6007, (PlantType)902 },
        { (AdvBuff)7000, (PlantType)971 },
        { (AdvBuff)7001, (PlantType)963 },
        { (AdvBuff)7002, (PlantType)999 },
        { (AdvBuff)7004, (PlantType)5006 },
        { (AdvBuff)7003, (PlantType)987 },
        { (AdvBuff)12000, (PlantType)940 },
        { (AdvBuff)12001, (PlantType)927 },
        { (AdvBuff)12002, (PlantType)1272 },
        { (AdvBuff)12003, (PlantType)1240 },
        { (AdvBuff)12004, (PlantType)1192 },
        { (AdvBuff)12005, (PlantType)910 },
        { (AdvBuff)12006, (PlantType)937 },
        { (AdvBuff)12007, (PlantType)943 },
        { (AdvBuff)12008, (PlantType)919 },
        { (AdvBuff)12009, (PlantType)951 },
        { (AdvBuff)12010, (PlantType)984 },
        { (AdvBuff)12011, (PlantType)942 },
        { (AdvBuff)12012, (PlantType)900 },
        { (AdvBuff)12013, (PlantType)985 },
        { (AdvBuff)12014, (PlantType)906 },
        { (AdvBuff)12015, (PlantType)980 },
        { (AdvBuff)12016, (PlantType)5001 },
        { (AdvBuff)12017, (PlantType)1261 },
        { (AdvBuff)12018, (PlantType)1142 },
        { (AdvBuff)12019, (PlantType)947 },
        { (AdvBuff)12020, (PlantType)966 },
        { (AdvBuff)12021, (PlantType)300 },
        { (AdvBuff)12022, (PlantType)1279 },
        { (AdvBuff)12023, (PlantType)979 },
        { (AdvBuff)12024, (PlantType)913 },
        { (AdvBuff)12025, (PlantType)305 },
        { (AdvBuff)12026, (PlantType)946 },
        { (AdvBuff)12028, (PlantType)312 },
        { (AdvBuff)12029, (PlantType)312 },
        { (AdvBuff)12030, (PlantType)957 },
        { (AdvBuff)12031, (PlantType)908 },
        { (AdvBuff)12032, (PlantType)903 },
        { (AdvBuff)12027, (PlantType)1484 },
        { (AdvBuff)15000, (PlantType)909 },
        { (AdvBuff)15001, (PlantType)909 },
        { (AdvBuff)15002, (PlantType)901 },
        { (AdvBuff)15003, (PlantType)901 },
        { (AdvBuff)15004, (PlantType)966 },
        { (AdvBuff)15005, (PlantType)966 },
        { (AdvBuff)15006, (PlantType)1279 },
        { (AdvBuff)15007, (PlantType)1279 },
        { (AdvBuff)1021, (PlantType)241 },
        { (AdvBuff)1022, (PlantType)241 },
    };
    public static List<PlantType> allStrongUltimtePlant = new List<PlantType>
    {
        (PlantType)903, (PlantType)901, (PlantType)904, (PlantType)902, (PlantType)909, (PlantType)910, (PlantType)914, (PlantType)915, (PlantType)913, (PlantType)924, (PlantType)927, (PlantType)934, (PlantType)911, (PlantType)940, (PlantType)941, (PlantType)943, (PlantType)947, (PlantType)951, (PlantType)953, (PlantType)954, (PlantType)957, (PlantType)958, (PlantType)960, (PlantType)977, (PlantType)984, (PlantType)985, (PlantType)997, (PlantType)5004
    };

    static TravelDictionary()
    {
        try
        {
            var asm = typeof(TravelDictionary).Assembly;
            foreach (var t in asm.GetTypes())
            {
                if (t == null || t.IsInterface || t.IsAbstract) continue;
                if (typeof(TravelPackage).IsAssignableFrom(t))
                {
                    try
                    {
                        if (Activator.CreateInstance(t) is TravelPackage pkg)
                            travelPackages[pkg.RouteBossType] = pkg;
                    }
                    catch { }
                }
            }
        }
        catch { }

        if (TravelMgr.AdvBuffData != null)
        {
            foreach (var kv in TravelMgr.AdvBuffData)
            {
                if (kv.Value != null && !advancedBuffsText.ContainsKey(kv.Key))
                    advancedBuffsText[kv.Key] = kv.Value.Description;
            }
        }

        if (TravelMgr.DeBuffData != null)
        {
            foreach (var kv in TravelMgr.DeBuffData)
            {
                if (kv.Value != null && !debuffData.ContainsKey(kv.Key))
                {
                    ZombieType zt = kv.Value is BaseDebuff bd ? bd.ZombieType : (ZombieType)0;
                    debuffData[kv.Key] = (kv.Value.Description, zt);
                }
            }
        }

        foreach (TravelUnlocks u in Enum.GetValues(typeof(TravelUnlocks)))
        {
            if (Enum.TryParse<PlantType>(u.ToString(), out var pt))
            {
                UnlockToPlant[u] = pt;
                PlantToUnlock[pt] = u;
            }
        }

        foreach (var sp in SpPlants.ToList())
        {
            if (PlantInfo.TryGetValue(sp, out var info) && info.Item1.HasValue)
                SpPlants.Add(info.Item1.Value);
        }
    }
}
