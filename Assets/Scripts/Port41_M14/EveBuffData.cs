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

public static class EveBuffData
{
    private static readonly Dictionary<EveBuff, string> BuffDescription;
    private static readonly Dictionary<EveZombieBuff, string> ZombieBuffDescription;

    public static string GetDescription(EveZombieBuff buff)
    {
        return ZombieBuffDescription != null && ZombieBuffDescription.TryGetValue(buff, out var s) ? s : "未命名";
    }
    public static string GetDescription(EveBuff buff)
    {
        return BuffDescription != null && BuffDescription.TryGetValue(buff, out var s) ? s : "未命名";
    }

    static EveBuffData()
    {
        BuffDescription = new Dictionary<EveBuff, string>
        {
            { EveBuff.强力打击, "本行的植物攻击力+50%" },
            { EveBuff.大蒜, "赋予本行第5列的植物大蒜效果" },
            { EveBuff.火焰支援, "每15秒，令本行的僵尸红温" },
            { EveBuff.火焰支援II, "每45秒，在本行触发一次伤害1800的火爆辣椒效果" },
            { EveBuff.寒冰支援, "每15秒，减速本行的僵尸，持续15秒" },
            { EveBuff.寒冰支援II, "每30秒，冻结本行的僵尸，持续5秒" },
            { EveBuff.魅惑支援, "每30秒，在本行生成一组魅惑僵尸" },
            { EveBuff.魅惑支援II, "每45秒，有50%概率魅惑本行的僵尸" },
            { EveBuff.恶作剧, "每20秒，尝试将本行的一只随机僵尸驱赶到相邻行" },
            { EveBuff.有内鬼, "每30秒，大幅延长相邻行植物的攻击间隔" },
            { EveBuff.五谷丰登, "每60秒，为全场植物回复20%最大生命值的血量，本行植物回复翻倍" },
            { EveBuff.坚如磐石, "本行的植物受到的伤害降低20%" },
            { EveBuff.捍卫之力, "本行第5列的植物受到的伤害降低80%" },
            { EveBuff.缓慢再生, "每30秒，为本行植物回血10%最大生命值" },
            { EveBuff.胜者为王, "对局开始时，赋予本行植物已获得积分x50的护盾" },
            { EveBuff.嫉妒, "对局开始时，降低积分最多的队伍的植物20%最大生命值" },
            { EveBuff.临时契约, "对局开始时，在第6列放置究极黑曜石高坚果，但他存在90秒后会消失" },
            { EveBuff.临时契约II, "对局开始时，在第7列放置究极樱桃战神，但他回血效率只有1%" },
            { EveBuff.破釜沉舟, "当队伍中的植物数量小于等于2时，本行植物获得200%攻击力加成" },
            { EveBuff.背水一战, "对局开始时，对本行植物造成90%最大生命值的伤害并将生命值上限降低50%，但获得200%攻击力加成" },
            { EveBuff.事不过三, "本行植物血量小于0时会以满血状态复活（碾压致死等其他方式死亡无效），加起来一共只有3次复活机会" },
            { EveBuff.接二连三, "对局开始时，本行第二列植物获得相当于第三列植物50%攻击力的攻击力加成，第三列植物获得相当于第二列植物50%攻击力的攻击力加成" },
            { EveBuff.一路凯歌, "每次获得第一名时，本行全部植物永久获得30%攻击力加成" },
            { EveBuff.有福同享, "本行植物回复生命值时，为相邻行同列的植物回复相当于本次回复的20%的生命值" },
            { EveBuff.有难同当, "本行植物损失生命值时，为相邻行同列的植物损失相当于本次损失的20%的生命值" },
            { EveBuff.盘外招, "无论胜利与否，都获得3积分" },
            { EveBuff.超级高手, "本行的第一个植物升为1星" },
            { EveBuff.动员兵, "每30秒，在本行从左到右种下1株豌豆射手（可以融合）" },
            { EveBuff.掉进陷阱了, "本行的植物死亡时会变成一个魅惑机枪橄榄球僵尸" },
            { EveBuff.公平决斗, "场上只存活自己和另外一队时，每秒清理植物多的一方的一株植物" },
            { EveBuff.掀桌子, "自己失败时，在相邻的队伍中生成10个随机僵尸" },
            { EveBuff.南瓜护卫, "对局开始时，在本行随机一格放置南瓜头" }
        };
        ZombieBuffDescription = new Dictionary<EveZombieBuff, string>
        {
            { EveZombieBuff.前段发力, "关卡开始时僵尸获得100%速度加成和100%血量加成，该加成在120秒内会逐步衰减" },
            { EveZombieBuff.后段发力, "关卡开始300秒后，僵尸逐步获得速度加成和血量加成，到达360秒后达到100%" },
            { EveZombieBuff.正当防卫, "僵尸受到伤害后，有20%概率对本行最靠前的植物造成1点伤害" },
            { EveZombieBuff.一鼓作气, "僵尸进入第五列后，获得0.5点固定速度加成" },
            { EveZombieBuff.忍无可忍, "僵尸受到10次伤害以后，获得0.5点固定速度加成" },
            { EveZombieBuff.应激反应, "僵尸血量首次低于50%时，获得0.5点固定速度加成" },
            { EveZombieBuff.将军威严, "植物的回血效率降低50%" },
            { EveZombieBuff.黑巨强化, "僵尸额外获得50%伤害减免" },
            { EveZombieBuff.软弱无力, "血量低于50%的植物的攻击力降低50%" },
            { EveZombieBuff.复仇心切, "本行僵尸死亡时，为本行其他僵尸提供10点固定攻击力加成" }
        };
    }
}

