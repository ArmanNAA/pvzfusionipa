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
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class PlayerShootingMenu : BaseMenu
{
    public bool first;
    public List<PlayerShootingWindow> options = new List<PlayerShootingWindow>();
    public List<TextMeshProUGUI> refreshText = new List<TextMeshProUGUI>();
    private Player player;
    private float? battleTimeScale;

    public PlayerShootingMenu()
    {
    }
    private static bool CanUpgrade(Player owner, PlayerWeaponType type) =>
        PlayerShootingManager.Instance != null && PlayerShootingManager.Instance.player == owner &&
        owner.TryGetWeapon(type, out var weapon) && weapon.level < owner.level * 2 + 3 &&
        PlayerShootingData._weaponBuffsMap.TryGetValue(type, out var upgrades) && upgrades.Length > 0;

    private static bool CanRecruit(Player owner, PlayerWeaponType type) =>
        !owner.TryGetWeapon(type, out _) &&
        (owner.playerWeapons?.Count(weapon => weapon != null) ?? 0) < Mathf.Clamp(owner.level, 1, 4);

    private static bool IsEligible(Player owner, PlayerWeaponType type, bool initial) =>
        owner != null && PlayerShootingData.WeaponPlantPairs.ContainsKey(type) &&
        (CanRecruit(owner, type) || !initial && CanUpgrade(owner, type));

    internal static bool HasOffers(Player owner, bool initial) =>
        PlayerShootingData.UnlockedWeapons.Any(type => IsEligible(owner, type, initial));

    private void InitOptions()
    {
        player = ShootingManager.Instance?.ShootingPlayer ?? PlayerShootingManager.Instance?.player;
        var weapons = PlayerShootingData.UnlockedWeapons.Where(type => IsEligible(player, type, first)).Distinct().ToList();
        foreach (var window in options)
        {
            if (window == null) continue;
            window.set = false;
            window.gameObject.SetActive(false);
        }
        if (weapons.Count == 0) return;

        for (int i = 0; i < options.Count && i < weapons.Count; ++i)
        {
            var window = options[i];
            if (window == null) continue;
            int selected = UnityEngine.Random.Range(i, weapons.Count);
            var weapon = weapons[selected];
            weapons[selected] = weapons[i];
            weapons[i] = weapon;
            window.weaponType = weapon;
            window.SetType(!first && CanUpgrade(player, weapon) && PlayerShootingData._weaponBuffsMap.TryGetValue(weapon, out var upgrades)
                ? upgrades[UnityEngine.Random.Range(0, upgrades.Length)] : PlayerWeaponBuff.GetNewWeapon);
            window.gameObject.SetActive(true);
            window.Interactable = player != null;
        }
    }
    public void Refresh()
    {
        if (!UIModalInput.CanReceive(this) || !HasOffers(player, first)) return;
        var board = Board.Instance;
        if (!first)
        {
            if (board == null) return;
            int cost = player.refreshCount > 0 ? 0 : GetRefreshPrice(player);
            if (board.theMoney < cost)
            {
                GameAPP.PlaySound(26, 0.5f, 1f);
                InGameText.Instance?.ShowText("金币不足", 3f, -400f);
                return;
            }
            if (player.refreshCount > 0) player.refreshCount--;
            board.theMoney -= cost;
            if (player.GetBuffCount(PlayerBuff.DamageFromRefresh) > 0)
                player.basicDamage += 0.005f;
            if (player.GetBuffCount(PlayerBuff.SunFromRefresh) > 0)
                board.GetSun(board.theSun / 10);
        }
        InitOptions();
        GameAPP.PlaySound(14);
    }

    private static int GetRefreshPrice(Player owner) =>
        Mathf.Max(5, 5 * (5 - owner.GetBuffCount(PlayerBuff.CheapRefresh)));
    public void SetOption(PlayerShootingWindow window)
    {
        if (window == null || !window.set || !window.Interactable || player == null ||
            !options.Contains(window) || !UIModalInput.CanReceive(this)) return;
        if (window.buffType != PlayerWeaponBuff.GetNewWeapon)
        {
            if (!CanUpgrade(player, window.weaponType)) return;
            PlayerShootingManager.Instance.GetBuff(window.buffType, window.weaponType);
        }
        else
        {
            if (!CanRecruit(player, window.weaponType)) return;
            var mount = player.weaponTransforms?.FirstOrDefault(slot =>
                slot != null && slot.GetComponentInChildren<PlayerWeapon>(true) == null);
            var instance = new GameObject($"{window.weaponType} weapon");
            instance.SetActive(false);
            instance.transform.SetParent(mount ?? player.center ?? player.transform, false);
            PlayerWeapon weapon;
            switch (window.weaponType)
            {
                case PlayerWeaponType.Pea: weapon = instance.AddComponent<Weapon_pea>(); break;
                case PlayerWeaponType.Puff: weapon = instance.AddComponent<Weapon_puff>(); break;
                case PlayerWeaponType.Star: weapon = instance.AddComponent<Weapon_star>(); break;
                case PlayerWeaponType.Fume:
                    var fumePrefab = Resources.Load<GameObject>("_other/playerweapon/Fume");
                    weapon = fumePrefab != null && fumePrefab.TryGetComponent<Weapon_fume>(out _)
                        ? Instantiate(fumePrefab, instance.transform, false).GetComponent<Weapon_fume>()
                        : instance.AddComponent<Weapon_fume>();
                    break;
                case PlayerWeaponType.Laser: weapon = instance.AddComponent<Weapon_laser>(); break;
                default:
                    Destroy(instance);
                    return;
            }
            weapon.player = player;
            weapon.theWeaponType = window.weaponType;
            instance.SetActive(true);
            if (PlayerShootingData.WeaponDataDic.TryGetValue(window.weaponType, out var stats))
            {
                weapon.damage = stats.Item1;
                weapon.shootInterval = stats.Item2;
                weapon.loadingInterval = stats.Item3;
            }
            player.EquipShootingWeapon(weapon);
        }
        GameAPP.PlaySound(14);
        PopMenu();
    }

    internal void PauseBattle()
    {
        battleTimeScale ??= Time.timeScale;
        Time.timeScale = 0f;
    }

    public override void OnExit()
    {
        if (battleTimeScale.HasValue && Mathf.Approximately(Time.timeScale, 0f))
            Time.timeScale = battleTimeScale.Value;
        battleTimeScale = null;
    }
    protected override void OnDestroy()
    {
        OnExit();
        base.OnDestroy();
    }

    private void Start()
    {
        InitOptions();
    }
    private void Update()
    {
        if (refreshText == null || refreshText.Count == 0) return;
        var current = player != null ? player : PlayerShootingManager.Instance?.player;
        string label = first || current == null ? "刷新"
            : current.refreshCount > 0 ? $"免费刷新({current.refreshCount})"
            : $"刷新({GetRefreshPrice(current)}金币)";
        foreach (var rt in refreshText)
            if (rt != null) rt.text = label;
    }
}
