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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public class CheatKey : MonoBehaviour
{
    public static KeyCode[] keyCodes;
    [SerializeField]
    private string key;
    private float timer;
    private readonly Dictionary<string, Action> CheatKeys = new Dictionary<string, Action>();

    public CheatKey()
    {
    }
    private void Awake()
    {
        CheatKeys["sun"] = () => Board.Instance?.GetSun(500);
        CheatKeys["money"] = () => EvolutionEconomy.AddMoney(1000);
        CheatKeys["cd"] = () => { if (Board.Instance != null) Board.Instance.freeCD = !Board.Instance.freeCD; };
    }
    private void CheckCheatCodes()
    {
        if (string.IsNullOrEmpty(key)) return;
        string lower = key.ToLowerInvariant();
        if (CheatKeys.TryGetValue(lower, out var act))
        {
            act?.Invoke();
            key = string.Empty;
        }
    }
    public void Test(PetType petType)
    {
        new PetData().LoadPet(Board.Instance, petType);
    }
                    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || TravelRogueDebugConsole.BlocksGameInput) return;
        timer += Time.deltaTime;
        if (!string.IsNullOrEmpty(Input.inputString))
        {
            key += Input.inputString;
            if (key.Length > 24) key = key.Substring(key.Length - 24);
            CheckCheatCodes();
        }
    }
}
