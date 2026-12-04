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

public class Page : MonoBehaviour
{
    public int Current
    {
        get
        {
            for (int i = 0; i < transform.childCount; i++)
                if (transform.GetChild(i).gameObject.activeSelf) return i;
            return 0;
        }
    }

                    public void ChangePage()
    {
        int count = transform.childCount;
        if (count <= 0) return;
        Show(Mathf.Clamp(Current, 0, count - 1));
        GameAPP.PlaySound(19);
    }
                    public void NextPage()
    {
        int count = transform.childCount;
        if (count <= 0) return;
        int next = Mathf.Clamp(Current + 1, 0, count - 1);
        Show(next);
        GameAPP.PlaySound(19);
    }

                public void LastPage()
    {
        int count = transform.childCount;
        if (count <= 0) return;
        int prev = Mathf.Clamp(Current - 1, 0, count - 1);
        Show(prev);
        GameAPP.PlaySound(19);
    }

            public void Show(int index)
    {
        int count = transform.childCount;
        if (count <= 0) return;
        int target = Mathf.Clamp(index, 0, count - 1);
        for (int i = 0; i < count; i++)
            transform.GetChild(i).gameObject.SetActive(i == target);
    }
}
