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

public class InputButton : UIButton, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public KeyCode keyCode;

    private const int LegacyMousePointer = int.MaxValue;
    private static readonly Dictionary<KeyCode, int> holdCounts = new Dictionary<KeyCode, int>();
    private int? heldPointer;
    private KeyCode heldKey;

    public InputButton()
    {
    }

    public new void OnPointerDown(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left
            || heldPointer.HasValue || !CanHold()) return;
        base.OnPointerDown(eventData);
        BeginHold(eventData.pointerId);
    }

    public new void OnPointerUp(PointerEventData eventData)
    {
        if (eventData == null) return;
        ReleasePointer(eventData.pointerId);
        base.OnPointerUp(eventData);
    }

    public new void OnPointerExit(PointerEventData eventData)
    {
        if (eventData == null || (heldPointer.HasValue && heldPointer != eventData.pointerId)) return;
        if (heldPointer.HasValue) CancelHold();
        base.OnPointerExit(eventData);
    }

    private void OnEnable() => UIModalInput.WorldInputBlocked += CancelWhenCovered;

    protected override void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= CancelWhenCovered;
        EndHold();
        base.OnDisable();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelHold();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) CancelHold();
    }

    private void CancelWhenCovered()
    {
        if (!UIModalInput.CanReceive(this)) CancelHold();
    }

    private void CancelHold()
    {
        EndHold();
        CancelPress();
    }

    private bool CanHold() => isActiveAndEnabled && Interactable && UIModalInput.CanReceive(this);

    private void BeginHold(int pointer)
    {
        if (keyCode == KeyCode.None || heldPointer.HasValue) return;
        heldPointer = pointer;
        heldKey = keyCode;
        GameAPP.keyCode = heldKey;
        if (holdCounts.TryGetValue(heldKey, out int count))
            holdCounts[heldKey] = count + 1;
        else
        {
            holdCounts.Add(heldKey, 1);
            GameAPP.keyCode2.Add(heldKey);
        }
        GameAPP.PlaySound(1);
        if (selectedLight != null) selectedLight.SetActive(true);
    }

    private void ReleasePointer(int pointer)
    {
        if (heldPointer == pointer) EndHold();
    }

    private void EndHold()
    {
        if (!heldPointer.HasValue) return;
        heldPointer = null;
        int count = holdCounts[heldKey];
        if (count > 1)
            holdCounts[heldKey] = count - 1;
        else
        {
            holdCounts.Remove(heldKey);
            GameAPP.keyCode2.Remove(heldKey);
        }
        if (selectedLight != null) selectedLight.SetActive(false);
    }

    protected override void OnMouseDown()
    {
        if (UsesCanvasPointer || !CanHold()) return;
        base.OnMouseDown();
        BeginHold(LegacyMousePointer);
    }

    protected override void OnMouseExit()
    {
        ReleasePointer(LegacyMousePointer);
        base.OnMouseExit();
    }

    protected override void OnMouseUp()
    {
        ReleasePointer(LegacyMousePointer);
        base.OnMouseUp();
    }

    protected override void OnMouseUpAsButton()
    {
        ReleasePointer(LegacyMousePointer);
        base.OnMouseUpAsButton();
    }
}
