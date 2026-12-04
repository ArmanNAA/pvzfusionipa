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
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel.EventNodes
{
    public static class EventToolOperations
    {
        public static InGameTool GetTool(EventToolType type) => GetCooldownTarget(type) as InGameTool;

        internal static bool TryGetCooldown(EventToolType type, out float duration, out float remaining)
        {
            switch (GetCooldownTarget(type))
            {
                case GloveMgr glove:
                    duration = glove.CooldownDuration;
                    remaining = glove.CooldownRemaining;
                    return true;
                case ShovelMgr shovel:
                    duration = shovel.CooldownDuration;
                    remaining = shovel.CooldownRemaining;
                    return true;
                case InGameTool tool:
                    duration = tool.ResolveCooldown(tool.fullCD);
                    remaining = tool.CD;
                    return true;
                default:
                    duration = remaining = 0f;
                    return false;
            }
        }

        internal static bool TrySetCooldown(EventToolType type, float duration, float remaining)
        {
            switch (GetCooldownTarget(type))
            {
                case GloveMgr glove:
                    glove.SetEventCooldown(duration, remaining);
                    return true;
                case ShovelMgr shovel:
                    shovel.SetEventCooldown(duration, remaining);
                    return true;
                case InGameTool tool:
                    tool.SetEventCooldown(duration, remaining);
                    return true;
                default:
                    return false;
            }
        }

        private static Behaviour GetCooldownTarget(EventToolType type)
        {
            var board = Board.Instance;
            var hudRoot = board != null ? board.theInGameUI : null;
            if (board != null && hudRoot == null) return null;

            var manager = hudRoot != null ? hudRoot.GetComponent<InGameUIMgr>() : InGameUIMgr.Instance;
            var hud = hudRoot != null ? hudRoot.GetComponent<InGameUI>() : InGameUI.Instance;
            var izHud = hudRoot != null ? hudRoot.GetComponent<InGameUI_IZ>() : InGameUI_IZ.Instance;
            switch (type)
            {
                case EventToolType.铲子:
                    var shovelBank = izHud != null ? izHud.shovel
                        : manager != null ? manager.ShovelBank
                        : hud != null ? hud.ShovelBank : null;
                    var shovel = FindHudTool<ShovelMgr>(shovelBank, tool => tool.defaultParent);
                    return shovel != null ? (Behaviour)shovel : FindLegacyTool(shovelBank, hudRoot == null ? Shovel.Instance : null);
                case EventToolType.手套:
                    var gloveBank = izHud != null ? izHud.glove
                        : manager != null ? manager.GloveBank
                        : hud != null ? hud.GloveBank : null;
                    var glove = FindHudTool<GloveMgr>(gloveBank, tool => tool.defaultParent);
                    return glove != null ? (Behaviour)glove : FindLegacyTool(gloveBank, hudRoot == null ? Glove.Instance : null);
                case EventToolType.锤子:
                    return FindLegacyTool(hud != null ? hud.HammerBank : null, hudRoot == null ? Hammer.Instance : null);
                case EventToolType.小推车:
                    var wheelBank = izHud != null ? izHud.wheel : hud != null ? hud.WheelBank : null;
                    return FindHudTool<Wheel>(wheelBank, tool => tool.defaultParent);
                default:
                    return null;
            }
        }

        private static T FindLegacyTool<T>(GameObject bank, T instance) where T : InGameTool
        {
            if (bank != null) return FindHudTool<T>(bank, tool => tool.defaultParent);
            return instance != null && instance.isActiveAndEnabled ? instance : null;
        }

        private static T FindHudTool<T>(GameObject bank, Func<T, GameObject> defaultParent) where T : Behaviour
        {
            if (bank == null) return null;
            // A tool can be configured before its bank is shown.
            var tool = bank.GetComponentInChildren<T>(true);
            if (tool != null && tool.enabled) return tool;

            // A held tool is temporarily parented outside the bank.
            var mouse = Mouse.Instance;
            var item = mouse != null ? mouse.theItemOnMouse : null;
            return item != null && item.TryGetComponent<T>(out tool) && tool.isActiveAndEnabled && defaultParent(tool) == bank
                ? tool : null;
        }

        public static EventToolType HeldType()
        {
            var mouse = Mouse.Instance;
            var item = mouse != null ? mouse.theItemOnMouse : null;
            if (item == null) return EventToolType.无;
            if (item.TryGetComponent<ShovelMgr>(out _) || item.TryGetComponent<Shovel>(out _)) return EventToolType.铲子;
            if (item.TryGetComponent<GloveMgr>(out _) || item.TryGetComponent<Glove>(out _)) return EventToolType.手套;
            if (item.TryGetComponent<Hammer>(out _)) return EventToolType.锤子;
            if (item.TryGetComponent<Wheel>(out _) || item.TryGetComponent<Mower>(out _)) return EventToolType.小推车;
            if (item.TryGetComponent<Bucket>(out _)) return EventToolType.桶;
            if (mouse.theIZECardOnMouse != null || item.TryGetComponent<IZECard>(out _)) return EventToolType.僵尸预览;
            if (mouse.theCardOnMouse != null || item.TryGetComponent<CardUI>(out _)) return EventToolType.植物预览;
            if (item.name != null && item.name.ToLowerInvariant().Contains("cannon")) return EventToolType.加农炮目标;
            return EventToolType.其他;
        }
    }
}
