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

public static class TravelRogueHexCatalog
{
    public static readonly IReadOnlyList<TravelRogueHexDefinition> All;
    private static readonly Dictionary<HexType, TravelRogueHexDefinition> definitionIndex;
    private static readonly IReadOnlyList<TravelRogueHexDefinition> CustomDefinitions;

    static TravelRogueHexCatalog()
    {
        CustomDefinitions = new TravelRogueHexDefinition[]
        {
            new TravelRogueHexDefinition { id = (HexType)100, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 1, name = "开源节流", description = "立即获得1000积分，利息上限提高至900积分。\n进入商店时，如果自上次入店后没有花费积分，额外获得900积分。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)101, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 1, name = "内鬼交易", description = "商店升级费用降低25%。\n每次升级商店后，刷新商品并直接获得其中最贵的3张卡牌。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)102, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 2, name = "概率事件", description = "每次成功刷新商店时，有45%概率获得1次免费刷新。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)103, tier = (TravelRogueHexTier)3, minStage = 3, maxStage = 3, name = "及时雨", description = "立即获得3张随机钻石品质究极植物卡、1个钻石模仿者和4次免费刷新。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)104, tier = (TravelRogueHexTier)3, minStage = 2, maxStage = 3, name = "本金充裕", description = "第二大关选择时获得2600积分，第三大关选择时获得4500积分。\n进入商店时，超过5000积分的部分每满1000积分获得1次免费刷新，每次最多3次。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)105, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 1, name = "猫瓜严选", description = "现在及之后每大关的第一个商店，商品改为4张不同植物的钻石品质卡，并获得300积分。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)106, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 1, name = "要就给", description = "每只敌方僵尸死亡时，有1%概率获得随机品质礼盒。\n每个节点最多触发3次。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)107, tier = (TravelRogueHexTier)3, minStage = 2, maxStage = 3, name = "超绝刷新", description = "立即获得1437次免费刷新，持续30秒。\n时间结束时清空全部剩余免费刷新次数。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)108, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 1, name = "恶魔契约", description = "商店升级改为消耗生命，每100积分升级费用折合1点生命。\n每次Boss战后恢复50点生命。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)109, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 1, name = "黄金矿工", description = "立即获得1个黄金礼盒。\n开启礼盒时，有50%概率获得低一级礼盒；木头礼盒不会生成更低品质礼盒。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)110, tier = (TravelRogueHexTier)3, minStage = 2, maxStage = 2, name = "超级小推车保护", description = "免疫一次致命进家伤害。\n触发后恢复至40点生命，并获得6000积分，每局只能触发一次。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)111, tier = (TravelRogueHexTier)3, minStage = 3, maxStage = 3, name = "戴夫保险", description = "立即获得已损失生命值×100的积分。\n每次战斗结束后恢复10点生命。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)112, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "飘飘严选", description = "每第5次刷新商店时，生成5张与备战席最左侧卡牌相同品质的商品，最高钻石。\n备战席为空时按木头品质生成。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)113, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 2, name = "装备批发商", description = "下一个Boss战后，获得每种基础装备各1件。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)114, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "不等价交换", description = "立即将当前生命值和积分按1点生命=100积分的比例交换。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)115, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 2, name = "军备供应链", description = "立即获得1个基础装备盒。\n接下来5次进入新节点时，每次再获得1个基础装备盒。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)116, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 2, name = "草坪军火更新", description = "立即获得2件随机进阶装备。\n每次进入新节点时，库存中的装备变为其他同等级装备。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)117, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 1, name = "全都要", description = "本局补给的候选项减少2项，领取时获得全部候选卡牌及其装备。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)118, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "词条供给", description = "获得1个好运令牌-词条。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
            new TravelRogueHexDefinition { id = (HexType)119, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "词条供给-彩", description = "获得1个好运令牌-词条，立即获得2000积分。", sourceId = 0, stageMask = 0, sourceDescription = "", adaptationReason = "" },
        };
        All = CreateAll();
        definitionIndex = new Dictionary<HexType, TravelRogueHexDefinition>();
        for (int i = 0; i < All.Count; i++)
        {
            var d = All[i];
            if (d != null && !definitionIndex.ContainsKey(d.id))
                definitionIndex[d.id] = d;
        }
    }

    private static IReadOnlyList<TravelRogueHexDefinition> CreateAll()
    {
        return GetInvestmentDefinitions()
            .Concat(GetPrismaticInvestmentDefinitions())
            .Concat(CustomDefinitions)
            .ToArray();
    }

    public static TravelRogueHexDefinition Find(HexType id)
    {
        return definitionIndex != null && definitionIndex.TryGetValue(id, out var def) ? def : null;
    }

    private static IEnumerable<TravelRogueHexDefinition> GetInvestmentDefinitions()
    {
        return new TravelRogueHexDefinition[]
        {
            new TravelRogueHexDefinition { id = (HexType)300, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "特战资金", description = "进入boss节点时，获得700积分。", sourceId = 100101, stageMask = 1, sourceDescription = "进入boss节点时，获得7枚金币。", adaptationReason = "金币1:100积分；经验每点抵扣100积分升级费用，抵至0自动升级且溢出继续抵扣后续等级，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)100102, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "特战资金+", description = "进入首领节点时，获得1100积分。", sourceId = 100102, stageMask = 2, sourceDescription = "进入首领节点时，获得11枚金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)100201, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "经验到账", description = "获得10点商店升级经验。", sourceId = 100201, stageMask = 1, sourceDescription = "获得10经验值。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)301, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "免费午餐", description = "获得11次免费刷新。", sourceId = 100301, stageMask = 6, sourceDescription = "获得11次免费刷新。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)100401, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "白银援军", description = "获得4个随机白银品质植物卡。", sourceId = 100401, stageMask = 1, sourceDescription = "获得4个随机2费角色。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)100402, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "黄金援军", description = "获得4个随机黄金品质植物卡。", sourceId = 100402, stageMask = 2, sourceDescription = "获得4个随机3费角色。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)100403, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "钻石援军", description = "获得4个随机钻石品质植物卡。", sourceId = 100403, stageMask = 4, sourceDescription = "获得4个随机4费角色。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)302, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "存款回报", description = "每次进入新节点时，如果在上个节点没有花费积分，则获得2次免费刷新。", sourceId = 100501, stageMask = 1, sourceDescription = "每次进入新节点时，如果在上个节点没有花费金币，则获得2次免费刷新。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)100601, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "尾款交付", description = "进入最后一个补给阶段后，获得3000积分。", sourceId = 100601, stageMask = 3, sourceDescription = "进入最后一个补给阶段后，获得30金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)100701, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "打捞种子库", description = "每次进入补给阶段后，随机获得一个未被选择的植物卡及其携带的装备。", sourceId = 100701, stageMask = 1, sourceDescription = "每次进入补给阶段后，随机获得一个未被选择的角色及其携带的装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)100702, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "打捞种子库+", description = "每次进入补给阶段后，随机获得一个未被选择的植物卡及其携带的装备。获得1个随机基础装备和400积分。", sourceId = 100702, stageMask = 2, sourceDescription = "每次进入补给阶段后，随机获得一个未被选择的角色及其携带的装备。获得1个随机简易装备和4金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)100901, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "胜利，还是胜利", description = "使当前连胜数变为4。获得400积分。", sourceId = 100901, stageMask = 1, sourceDescription = "使当前连胜数变为4。获得4金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)101101, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "黄金期货", description = "5个节点后，进行一次黄金海克斯三选一，每个选项可免费刷新1次。", sourceId = 101101, stageMask = 1, sourceDescription = "5个节点后，进行一次不能刷新的黄金投资策略三选一。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)303, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "军火贸易", description = "获得1个【基础装备盒】，获得400积分。", sourceId = 101401, stageMask = 1, sourceDescription = "获得1个【简易武装箱】，获得4金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)101402, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "军火贸易+", description = "获得1个【基础装备盒】，获得800积分。", sourceId = 101402, stageMask = 2, sourceDescription = "获得1个【简易武装箱】，获得8金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)101601, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "人才激励", description = "获得1个【模仿者】，4个节点后，获得1个【模仿者】。拖到卡牌上可获得对应植物的黄金品质卡牌。", sourceId = 101601, stageMask = 1, sourceDescription = "获得1个【员工投影仪】，4个节点后，获得1个【员工投影仪】。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)101602, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "人才激励+", description = "获得1个【模仿者】，3个节点后，获得1个【模仿者】。拖到卡牌上可获得对应植物的黄金品质卡牌。", sourceId = 101602, stageMask = 2, sourceDescription = "获得1个【员工投影仪】，3个节点后，获得1个【员工投影仪】。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)304, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "成长基金", description = "商店首次达到8级时，获得4000积分。", sourceId = 101701, stageMask = 3, sourceDescription = "在你到达9级时，提供40金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)305, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "武力刷新", description = "每次将两件基础装备合成为进阶装备时获得2次免费刷新", sourceId = 101801, stageMask = 2, sourceDescription = "合成装备时，获得2次刷新。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)101901, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "节省工位", description = "接下来3个节点备战席限3格。随后，获得3件随机基础装备。", sourceId = 101901, stageMask = 1, sourceDescription = "在接下来3个节点只有3个备战席位置。随后，获得3件简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)102001, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "躺平", description = "你无法在商店购买植物卡和刷新，持续3个节点。在此之后，获得2000积分。", sourceId = 102001, stageMask = 1, sourceDescription = "你无法在商店购买角色和刷新，持续3个节点。在此之后，获得20金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)102101, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "草坪植物流动", description = "立即获得200积分。每次进入新节点时，备战席第7至9格的卡牌变为随机同品质植物，棱彩和至尊红卡不参与变换。", sourceId = 102101, stageMask = 1, sourceDescription = "每次进入新节点时，处在备战席最右侧3个位置的角色变为随机的同费用角色。获得2金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)102201, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "猫瓜干预", description = "下一次和每4次商店刷新都将是全黄金品质植物卡。获得5次免费刷新。", sourceId = 102201, stageMask = 2, sourceDescription = "下一次和每4次商店刷新都将是全3费角色。获得5次刷新。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)102401, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "扩充团队", description = "获得2个木头品质植物卡，2个白银品质植物卡和1个黄金品质植物卡。", sourceId = 102401, stageMask = 1, sourceDescription = "获得2个1费角色，2个2费角色和1个3费角色。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)102501, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "武装支援", description = "获得1件随机基础装备和2个随机黄金品质植物卡。", sourceId = 102501, stageMask = 3, sourceDescription = "获得1件随机简易装备和2个随机3费角色。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)102502, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "武装支援+", description = "获得1件随机基础装备和1个随机钻石品质植物卡，获得600积分。", sourceId = 102502, stageMask = 4, sourceDescription = "获得1件随机简易装备和1个随机4费角色，获得6金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)306, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "草坪军火更新-银", description = "每次进入新节点时，你物品栏里的装备变为同品质的其他装备。获得1件随机基础装备。", sourceId = 130101, stageMask = 3, sourceDescription = "每次进入新节点时，你物品栏里的装备变为同品质的其他装备。获得1件随机简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)130201, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "许诺究极", description = "在进入7个新节点后，获得1个究极装备盒。", sourceId = 130201, stageMask = 1, sourceDescription = "在进入7个节点后，获得1个【特权武装箱】。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)130301, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "赌神-银", description = "获得一个【装备骰子】。", sourceId = 130301, stageMask = 3, sourceDescription = "获得一个【随便骰子】。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)200, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "加油站", description = "现在及每次进入新节点时获得1次免费刷新，立刻获得800积分。", sourceId = 200301, stageMask = 1, sourceDescription = "现在及每次进入新节点时获得1次免费刷新，立刻获得8金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)200401, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "价值补给-金", description = "获得1张随机白银植物卡；每个新节点获得同种木头卡，补给后额外获得2张同种木头卡。", sourceId = 200401, stageMask = 1, sourceDescription = "获得1个随机的2星1费角色。每次进入新节点时，获得1星的该角色，补给后额外获得2个，持续至本局游戏结束。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)204, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "枪在手", description = "立刻获得1件随机基础装备，首领战后，获得1件随机基础装备。", sourceId = 200501, stageMask = 1, sourceDescription = "立刻获得1件随机简易装备，首领战后，获得1件随机简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)200601, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "小复制", description = "获得2个【模仿者】。获得700积分。拖到卡牌上可获得对应植物的黄金品质卡牌。", sourceId = 200601, stageMask = 1, sourceDescription = "获得2个【员工投影仪】。获得7金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)200602, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "小复制+", description = "获得2个【模仿者】。获得1300积分。拖到卡牌上可获得对应植物的黄金品质卡牌。", sourceId = 200602, stageMask = 2, sourceDescription = "获得2个【员工投影仪】。获得13金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)201101, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "彩虹期货", description = "5个节点后，进行一次棱彩海克斯三选一，每个选项可免费刷新1次。", sourceId = 201101, stageMask = 1, sourceDescription = "5个节点后，进行一次不能刷新的棱彩投资策略三选一。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)201201, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "采购专员-金", description = "每第7次刷新生成5张同品质商品，品质取备战席最左侧卡牌，最高钻石，空备战按木头。", sourceId = 201201, stageMask = 7, sourceDescription = "每7次刷新，商店会刷出5张费用相同的角色，费用为你备战席最左侧角色的费用。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。原始位面列表为空且语义未知，本作明确适配为大关1至3。" },
            new TravelRogueHexDefinition { id = (HexType)201, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "长期主义", description = "现在及接下来3次进入新节点时，每次获得700积分。", sourceId = 201301, stageMask = 2, sourceDescription = "现在及接下来3次进入新节点时，每次获得7金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)201302, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "长期主义+", description = "现在及接下来3次进入新节点时，每次获得900积分。", sourceId = 201302, stageMask = 4, sourceDescription = "现在及接下来3次进入新节点时，每次获得9金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)201701, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "嘴硬", description = "立即获得600积分。僵尸进家伤害增加5点，但失败仍保留进入战斗时的连胜。", sourceId = 201701, stageMask = 3, sourceDescription = "战斗失败时，受到的小队生命值伤害提高5点，但能维持原来的连胜数。获得6金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)230201, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "战术小刀祝福", description = "获得1件战术小刀。全体植物获得30%攻击力和5%独立伤害增幅。", sourceId = 230201, stageMask = 7, sourceDescription = "获得1个【折叠小刀】。我方小队获得30%前台强度和5%伤害增幅。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。原始位面列表为空且语义未知，本作明确适配为大关1至3。" },
            new TravelRogueHexDefinition { id = (HexType)230301, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "战术手炮祝福", description = "获得1件战术手炮。全体植物获得30%攻击力，卡牌冷却缩短15%。", sourceId = 230301, stageMask = 7, sourceDescription = "获得1个【和平手枪】。我方小队获得30%后台强度和15初始能量。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。原始位面列表为空且语义未知，本作明确适配为大关1至3。" },
            new TravelRogueHexDefinition { id = (HexType)230401, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "生命之花祝福", description = "获得1件生命之花。全体植物生命提高15%，治疗量提高5%。", sourceId = 230401, stageMask = 7, sourceDescription = "获得1个【生命之花】。我方小队获得15%生命增幅和5%治疗强度。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。原始位面列表为空且语义未知，本作明确适配为大关1至3。" },
            new TravelRogueHexDefinition { id = (HexType)230501, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "战术护盾祝福", description = "获得1件战术护盾。全体植物受到伤害降低15%，获得护盾量提高5%。", sourceId = 230501, stageMask = 7, sourceDescription = "获得1个【量产型装甲】。我方小队获得15%伤害减免和5%护盾强度。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。原始位面列表为空且语义未知，本作明确适配为大关1至3。" },
            new TravelRogueHexDefinition { id = (HexType)101501, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "以战养战", description = "在遭遇节点战斗后，获得1个【基础装备盒】。获得600积分。", sourceId = 101501, stageMask = 1, sourceDescription = "在遭遇节点战斗后，获得1个【简易武装箱】。获得6金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)102701, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "全员晋升", description = "品质低于钻石的出战卡牌变为高1级品质的随机植物，最高钻石，保留装备和价值；钻石、棱彩与至尊红卡不变。", sourceId = 102701, stageMask = 2, sourceDescription = "场上的所有角色会永久升级成比自身高1费的随机角色(最大5费)。获得2个【拆装扳手】。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)102801, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "植物重组", description = "出售全部卡牌并返还装备；获得1张钻石、2张黄金、2张白银随机植物卡。", sourceId = 102801, stageMask = 2, sourceDescription = "出售场上和备战席的所有角色。获得1个随机的2星3费角色、2个2星2费角色和2个2星1费角色。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)102901, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "合并同类项", description = "刷新商店时，若刷新的植物卡中出现2个相同的植物卡，获得100积分。获得4次免费刷新。", sourceId = 102901, stageMask = 1, sourceDescription = "刷新商店时，若刷新的角色中出现2个相同的角色，获得1金币。获得4次免费刷新。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)103101, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "招聘资金", description = "获得2张白银聘用书，获得400积分。", sourceId = 103101, stageMask = 1, sourceDescription = "获得2张3费聘用书，获得4金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)103102, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "招聘资金+", description = "获得2张白银聘用书，获得500积分。", sourceId = 103102, stageMask = 4, sourceDescription = "获得2张4费聘用书，获得5金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)130501, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "保险", description = "每损失20点小队生命值，获得500积分和1个随机基础装备。", sourceId = 130501, stageMask = 1, sourceDescription = "每损失20点小队生命值，获得5金币和1个随机简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)307, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "自由市场", description = "随机基础装备奖励改为基础装备盒；立即获得1个基础装备盒。", sourceId = 130601, stageMask = 1, sourceDescription = "每当你将要获得一件简易装备时，改为获得1个【简易武装箱】。获得1个随机的简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)130701, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "先亏后盈", description = "损失20点小队生命值，4个节点后获得2个【基础装备盒】。", sourceId = 130701, stageMask = 3, sourceDescription = "损失20点小队生命值，4个节点后获得2个【简易武装箱】。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)202101, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "大裁员", description = "出售场上和备战席的所有植物卡，获得双倍价格的积分。获得6次免费刷新。", sourceId = 202101, stageMask = 2, sourceDescription = "出售场上和备战席的所有角色，获得双倍价格的金币。获得6次免费刷新。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)202201, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "白银晋升", description = "获得1200积分；下一张购买的白银品质商品卡提升为黄金。", sourceId = 202201, stageMask = 4, sourceDescription = "你购买的下1个4费角色将立刻升到2星。获得12金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)202301, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "降本增效", description = "出售场上和备战席的所有植物卡，获得双倍价格的积分。你接下来6次购买植物卡是免费的。", sourceId = 202301, stageMask = 2, sourceDescription = "出售场上和备战席的所有角色，获得双倍价格的金币。你接下来6次购买角色是免费的。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)202501, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "超发积分", description = "暂存当前全部积分，进入5个新节点后返还暂存积分并额外获得7000积分。", sourceId = 202501, stageMask = 2, sourceDescription = "失去你现在所有的金币，并在5个节点后，获得该金币数+70的总金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)203101, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "大扩招", description = "先从已有积分中每扣400积分获得1张随机黄金植物卡，最多扣4000积分；再获得1600积分和1个模仿者。拖到卡牌上可获得对应植物的黄金品质卡牌。", sourceId = 203101, stageMask = 4, sourceDescription = "扣除你的金币，每损失4金币，获得一个随机4费角色，最多扣除40金币。获得1个【完美投影仪】和16金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)203201, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "白银投资", description = "立刻进行一次白银海克斯三选一，每个选项可免费刷新1次。3个节点后，再获得一个。", sourceId = 203201, stageMask = 3, sourceDescription = "立刻进行一次白银投资策略三选一，选择有3次刷新机会。3个节点后，再获得一个。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)203301, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "专家招募", description = "获得2个究极邀请函，每个可从4种随机黄金品质究极植物中选择1张，获得400积分。", sourceId = 203301, stageMask = 2, sourceDescription = "获得2个5费聘用书，获得4金币。", adaptationReason = "5费聘用书适配为究极邀请函，四选一获得黄金品质究极植物；金币1:100积分，保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)205, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "草坪军火更新-金", description = "每次进入新节点时，你物品栏里的装备变为同品质的其他装备。获得2件随机基础装备。", sourceId = 230601, stageMask = 7, sourceDescription = "每次进入新节点时，你物品栏里的装备变为同品质的其他装备。获得2件随机简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。原始位面列表为空且语义未知，本作明确适配为大关1至3。" },
            new TravelRogueHexDefinition { id = (HexType)206, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "回收计划", description = "出售植物卡时，会将进阶装备拆分成基础装备。获得1件进阶装备，并在5个节点后获得1件随机基础装备。", sourceId = 230701, stageMask = 1, sourceDescription = "出售角色时，会将进阶装备拆分成简易装备。获得1件进阶装备，并在5个节点后获得1件随机简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)207, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "升级锅炉", description = "获得2个大麦。本局对基础装备使用大麦时，改为随机进阶装备。", sourceId = 230801, stageMask = 3, sourceDescription = "对简易装备使用冶金炉会使其变为随机进阶装备，获得2个【冶金炉】。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)251301, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "OOTD-金", description = "己方卡牌每穿戴一种不同装备，为全体植物提供3%生命和6%攻击力。", sourceId = 251301, stageMask = 6, sourceDescription = "我方小队每穿戴一件不同的装备，获得3%生命提高，6%前/后台强度。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)200101, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "定期福利", description = "立刻获得400积分，并且在每次进入新节点时，获得200积分。", sourceId = 200101, stageMask = 1, sourceDescription = "立刻获得4个金币，并且在每次进入新节点时，获得2金币。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)230702, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "回收计划+", description = "出售植物卡时，会将进阶装备拆分成基础装备。获得1件进阶装备，并在4个节点后获得1件随机基础装备。", sourceId = 230702, stageMask = 6, sourceDescription = "出售角色时，会将进阶装备拆分成简易装备。获得1件进阶装备，并在4个节点后获得1件随机简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)101102, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "黄金期货+", description = "4个节点后，进行一次黄金海克斯三选一，每个选项可免费刷新1次。", sourceId = 101102, stageMask = 2, sourceDescription = "4个节点后，进行一次不能刷新的黄金投资策略三选一。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)200502, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "枪在手+", description = "立刻获得2件随机基础装备，boss战后，获得1件随机基础装备。", sourceId = 200502, stageMask = 2, sourceDescription = "立刻获得2件随机简易装备，首领战后，获得1件随机简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)201102, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "彩虹期货+", description = "4个节点后，进行一次棱彩海克斯三选一，每个选项可免费刷新1次。", sourceId = 201102, stageMask = 2, sourceDescription = "4个节点后，进行一次不能刷新的棱彩投资策略三选一。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)203302, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "专家招募+", description = "获得2个究极邀请函，每个可从4种随机黄金品质究极植物中选择1张，获得1200积分。", sourceId = 203302, stageMask = 4, sourceDescription = "获得2个5费聘用书，获得12金币。", adaptationReason = "5费聘用书适配为究极邀请函，四选一获得黄金品质究极植物；金币1:100积分，保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)130901, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "好运令牌-银", description = "进入3个节点后，获得1个【好运令牌】。点击后随机出现10件不重复的进阶装备，自选1件。", sourceId = 130901, stageMask = 3, sourceDescription = "进入3个节点后，获得1个【好运令牌】。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)231501, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "好运令牌-金", description = "获得1个【好运令牌】和1件随机基础装备。令牌点击后随机出现10件不重复的进阶装备，自选1件。", sourceId = 231501, stageMask = 7, sourceDescription = "获得1个【好运令牌】和1件随机简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。原始位面列表为空且语义未知，本作明确适配为大关1至3。" },
            new TravelRogueHexDefinition { id = (HexType)131001, tier = (TravelRogueHexTier)1, minStage = 1, maxStage = 3, name = "全都要-银", description = "本局游戏中，补给阶段的可选项减少2个。下1个补给阶段选择后，额外获得所有未选择的植物卡及装备。", sourceId = 131001, stageMask = 3, sourceDescription = "本局游戏中，补给阶段的可选项减少2个。下1个补给阶段选择后，额外获得所有未选择的角色及装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)203501, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "全都要-金", description = "本局游戏中，补给阶段的可选项减少2个。下2个补给阶段选择后，额外获得所有未选择的植物卡及装备。", sourceId = 203501, stageMask = 2, sourceDescription = "本局游戏中，补给阶段的可选项减少2个。下2个补给阶段选择后，额外获得所有未选择的角色及装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。保留明确位面限制。" },
            new TravelRogueHexDefinition { id = (HexType)231601, tier = (TravelRogueHexTier)2, minStage = 1, maxStage = 3, name = "好运来", description = "合成普通进阶装备时，改为获得1枚【好运令牌】。获得2件随机基础装备。令牌点击后随机出现10件不重复的进阶装备，自选1件。", sourceId = 231601, stageMask = 7, sourceDescription = "合成与获得进阶装备时，改为获得一个【好运令牌】。获得2件随机简易装备。", adaptationReason = "金币1:100积分；经验为100积分/点的升级抵扣，费用对应品质，2星为品质+1；专属系统资源按本作对应道具适配。原始位面列表为空且语义未知，本作明确适配为大关1至3。" },
        };
    }

    private static IEnumerable<TravelRogueHexDefinition> GetPrismaticInvestmentDefinitions()
    {
        return new TravelRogueHexDefinition[]
        {
            new TravelRogueHexDefinition { id = (HexType)300801, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "利息上调", description = "立即获得2500积分，利息上限提高至1000积分。", sourceId = 300801, stageMask = 1, sourceDescription = "获得25金币。你的最大利息提升至10金币。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)300901, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "买断制", description = "立即获得1500积分，本局不再获得利息。每进入一个新节点获得4点升级经验。", sourceId = 300901, stageMask = 1, sourceDescription = "你不再获得利息。即刻获得15金币。每次进入新节点时，获得4经验。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)301201, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "棱彩礼盒", description = "下一个奖励节点额外获得钻石聘用书、进阶装备盒和黄金礼盒各1个。", sourceId = 301201, stageMask = 1, sourceDescription = "在下个奖励节点额外获取一个棱彩晶矿，里面装满了丰厚的战利品。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)301301, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "晋升名额", description = "每次升级商店，使一张品质低于钻石的未售商品变为高1档品质的另一种随机植物，保留原价；最高钻石。", sourceId = 301301, stageMask = 6, sourceDescription = "购买经验时，使商店中的一个随机角色变为高1费的另一个随机角色。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)301601, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "淘金客", description = "每次消耗积分刷新商店，获得1点升级经验。", sourceId = 301601, stageMask = 3, sourceDescription = "你每次消耗金币刷新商店，都会获得2经验值。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)330101, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "优势火力论", description = "获得1张究极赋予卡和1个基础装备盒。", sourceId = 330101, stageMask = 6, sourceDescription = "获得1个【特权赋予卡】和1个【简易武装箱】。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)330701, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "手炮发烧友", description = "获得5件战术手炮；佩戴者每把战术手炮额外增加5%伤害", sourceId = 330701, stageMask = 6, sourceDescription = "获得5个【和平手枪】。【和平手枪】提供5%幸运一击率。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)301202, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "棱彩矿+", description = "下一个奖励节点额外获得钻石聘用书、进阶装备盒和黄金礼盒各1个。", sourceId = 301202, stageMask = 6, sourceDescription = "在下个奖励节点额外获取一个棱彩晶矿，里面装满了丰厚的战利品。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)302201, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "黄金投资", description = "立即进行一次黄金海克斯三选一，每个选项可免费刷新1次；进入3个新节点后，再进行一次相同选择。", sourceId = 302201, stageMask = 3, sourceDescription = "立刻进行一次黄金品质投资策略三选一，选择有3次刷新机会。3个节点后，再获得一个。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)302401, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "伟大征服", description = "获得12点升级经验；连胜积分奖励变为3倍，敌人生命额外提高当前连胜数×10%。", sourceId = 302401, stageMask = 1, sourceDescription = "连胜奖励变为3倍，敌人难度+N，N为你的当前连胜数。获得12经验。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)302601, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "价值补给•彩", description = "获得1张随机黄金品质植物卡。每个新节点获得1张该植物的白银卡；每次领完补给后额外获得2张白银卡，持续本局。", sourceId = 302601, stageMask = 1, sourceDescription = "获得1个随机的2星2费角色。每次进入新节点时，获得1星的该角色，补给后额外获得2个，持续至本局游戏结束。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)302701, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "节假日礼盒", description = "随机获得一个大型礼包：5000积分、2张钻石卡、3个进阶装备盒，或4个基础装备盒加4次免费刷新。", sourceId = 302701, stageMask = 4, sourceDescription = "获得随机的大笔奖励。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)351001, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "基本保障", description = "至少佩戴1件装备的植物获得20%生命和16%伤害。", sourceId = 351001, stageMask = 7, sourceDescription = "至少携带1件装备的角色获得20%生命增幅和16%伤害增幅。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。原配置位面列表为空，含义未证实；本作显式开放第1～3大关。" },
            new TravelRogueHexDefinition { id = (HexType)331401, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "独家代言", description = "从3件不同进阶装备中选1件获得。本局后续获得该配方的任一种基础材料时，改为获得所选进阶装备。", sourceId = 331401, stageMask = 1, sourceDescription = "从3件进阶装备中选择一件获取。本局游戏中，你获得组成该装备的简易装备时，改为获得该进阶装备。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)331601, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "好运令牌（彩）", description = "现在获得1枚好运令牌；之后每进入4个新节点，再获得1枚。点击后随机出现10件不重复的进阶装备，自选1件。", sourceId = 331601, stageMask = 2, sourceDescription = "获得1个【好运令牌】。每累计进入4个节点后，获得1个【好运令牌】。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)332001, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "脱颖而出", description = "每场战斗开始时，佩戴3件装备的卡牌及场上植物，从其中的进阶装备中随机1件临时变为究极装备，持续本场；没有进阶装备则不生效。", sourceId = 332001, stageMask = 7, sourceDescription = "穿戴3件装备的角色在进入战斗时，会将其中随机一件变为特权装备，持续到战斗结束。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。原配置位面列表为空，含义未证实；本作显式开放第1～3大关。" },
            new TravelRogueHexDefinition { id = (HexType)332301, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "融合召唤", description = "给已佩戴普通进阶装备的卡牌再装同名普通进阶装备时，消耗新装的1件，将原装备变为对应究极装备；立即获得1个基础装备盒。", sourceId = 332301, stageMask = 7, sourceDescription = "给角色穿戴2件相同进阶装备时，它们会合成为对应的特权装备。获得1个【简易武装箱】。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。原配置位面列表为空，含义未证实；本作显式开放第1～3大关。" },
            new TravelRogueHexDefinition { id = (HexType)352101, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "乱成一锅粥", description = "立即获得5次免费刷新和1000积分。每进入新节点，备战席最左6个位置的卡牌变为随机同品质植物，棱彩和至尊红卡不参与变换。", sourceId = 352101, stageMask = 1, sourceDescription = "每次进入新节点时，处在备战席最左侧6个位置的角色变为随机的同费用角色。立刻获得5次免费刷新和10金币。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
            new TravelRogueHexDefinition { id = (HexType)352102, tier = (TravelRogueHexTier)3, minStage = 1, maxStage = 3, name = "乱成一锅粥+", description = "立即获得7次免费刷新和1400积分。每进入新节点，备战席最左6个位置的卡牌变为随机同品质植物，棱彩和至尊红卡不参与变换。", sourceId = 352102, stageMask = 2, sourceDescription = "每次进入新节点时，处在备战席最左侧6个位置的角色变为随机的同费用角色。立刻获得7次免费刷新和14金币。", adaptationReason = "1原金币=100积分；原经验作为升级抵扣；费用对应卡品质，2星再升1档，3星再升2档。" },
        };
    }

    public static List<HexType> RollChoices(int stage, IEnumerable<HexType> owned)
    {
        var selected = owned != null ? new HashSet<HexType>(owned) : new HashSet<HexType>();
        var candidates = new List<TravelRogueHexDefinition>();
        for (int i = 0; i < All.Count; i++)
        {
            var d = All[i];
            if (d != null && !selected.Contains(d.id) && d.Available(stage))
                candidates.Add(d);
        }
        var result = new List<HexType>(3);
        while (result.Count < 3 && candidates.Count > 0)
        {
            int idx = UnityEngine.Random.Range(0, candidates.Count);
            result.Add(candidates[idx].id);
            candidates.RemoveAt(idx);
        }
        return result;
    }

    public static float ZombieMultiplier(IEnumerable<HexType> ids, ICollection<HexType> futures = null)
    {
        float mult = 1f;
        if (ids == null) return mult;
        foreach (var id in ids)
        {
            if (futures != null && futures.Contains(id)) continue;
            var def = Find(id);
            if (def == null) continue;
            if (def.tier == TravelRogueHexTier.Gold) mult *= 1.3f;
            else if (def.tier == TravelRogueHexTier.Prismatic) mult *= 1.6f;
        }
        return mult;
    }
}
