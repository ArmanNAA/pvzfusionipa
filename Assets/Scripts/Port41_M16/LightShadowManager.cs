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

public class LightShadowManager : MonoBehaviour
{
    public Board board;
    private float timer;

    private IEnumerator SwitchWorld()
    {
        var pool = board.sceneType == SceneType.Pool || board.sceneType == SceneType.NightPool;
        var next = pool ? (board.isNight ? SceneType.Pool : SceneType.NightPool)
            : (board.isNight ? SceneType.Day : SceneType.Night);
        var asset = Resources.Load<GameObject>(GameLevel.Scene.SceneManager.GetBackgroundPath(next));
        var template = asset != null ? asset.transform.Find("bg") : null;
        var current = board.transform.Find("bg");
        if (template == null || current == null) yield break;

        // The day and night variants share their lawn. Replace only the backdrop art.
        var incoming = Instantiate(template, current.parent, false);
        var incomingSprites = incoming.GetComponentsInChildren<SpriteRenderer>(true);
        var outgoingSprites = current.GetComponentsInChildren<SpriteRenderer>(true);
        var incomingColors = incomingSprites.Select(sprite => sprite.color).ToArray();
        var outgoingColors = outgoingSprites.Select(sprite => sprite.color).ToArray();
        board.sceneType = next;
        board.isNight = board.boardTag.isNight = next == SceneType.Night || next == SceneType.NightPool;
        for (float progress = 0f; progress < 1f; progress += Time.unscaledDeltaTime)
        {
            Fade(incomingSprites, incomingColors, progress);
            Fade(outgoingSprites, outgoingColors, 1f - progress);
            yield return null;
        }
        Fade(incomingSprites, incomingColors, 1f);
        current.gameObject.SetActive(false);
        Destroy(current.gameObject);
        incoming.name = "bg";
    }

    private static void Fade(SpriteRenderer[] sprites, Color[] colors, float opacity)
    {
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;
            var color = colors[i];
            color.a *= opacity;
            sprites[i].color = color;
        }
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || board == null || board.over) return;
        timer += Time.deltaTime;
        if (timer >= 30f)
        {
            timer -= 30f;
            StartCoroutine(SwitchWorld());
        }
    }

    private void Awake()
    {
        if (board == null) board = Board.Instance;
    }
}

