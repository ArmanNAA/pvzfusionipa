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

public class Garden : MonoBehaviour
{
    private Color previewGridColor = Color.white;
    public static Garden Instance;
    [Header("常量")]
    private const int particleLayer = 2;
    [Header("引用")]
    public Tilemap tilemap;
    public Tilemap treeTile;
    public Tilemap freeBox;
    public Tilemap waterBox;
    public GardenPlayer player;
    public BigGardenUI ui;
    [Header("鼠标位置")]
    public Vector2 mousePosition;
    public Vector2Int mouseCell;
    public Vector2Int mouseStartCell;
    public Vector2Int mouseEndCell;
    [Header("鼠标数据")]
    public bool free;
    public BaseTool toolOnMouse;
    public GardenCard cardOnMouse;
    public PropCard propCardOnMouse;
    public BigGardenPlant plantOnMouse;
    public GardenEquipment equipmentOnMouse;
    public GameObject previewFollowMouse;
    public GameObject previewOnWorld;
    [Header("框选数据")]
    public List<BigGardenPlant> plantOnFrame = new List<BigGardenPlant>();
    public GameObject frameRange;
    [Header("植物数据")]
    public Dictionary<ValueTuple<int, int>, BigGardenPlant> plants = new Dictionary<ValueTuple<int, int>, BigGardenPlant>();
    public BigGardenPlant highLightPlant;
    [Header("设备数据")]
    public Dictionary<ValueTuple<int, int>, GardenEquipment> equipments = new Dictionary<ValueTuple<int, int>, GardenEquipment>();
    public GardenEquipment highLightEquipment;
    [Header("私有变量")]
    private float freeBoxFlashTimer;
    private bool framing;

    public Garden()
    {
    }
    private void Awake()
    {
        Instance = this;
    }
private void FlashUpdate()
    {
        freeBoxFlashTimer += Time.deltaTime;
        if (freeBox != null)
        {
            float a = free ? (0.35f + 0.35f * Mathf.Sin(Time.time * 4f)) : 0f;
            var c = freeBox.color;
            c.a = Mathf.Clamp01(a);
            freeBox.color = c;
        }
    }
    public GardenEquipment GetGardenEquipment(int theColumn, int theRow)
    {
        return equipments != null && equipments.TryGetValue((theColumn, theRow), out var eq) ? eq : null;
    }
    public BigGardenPlant GetPlant(int theColumn, int theRow)
    {
        return plants != null && plants.TryGetValue((theColumn, theRow), out var p) ? p : null;
    }
    public List<BigGardenPlant> GetPlants(int theColumn, int theRow, int range)
    {
        var list = new List<BigGardenPlant>();
        if (plants == null) return list;
        foreach (var kv in plants)
        {
            if (kv.Value != null && Mathf.Abs(kv.Key.Item1 - theColumn) <= range && Mathf.Abs(kv.Key.Item2 - theRow) <= range)
                list.Add(kv.Value);
        }
        return list;
    }
private void HighLightUpdate()
    {
        var curPlant = GetPlant(mouseCell.x, mouseCell.y);
        if (highLightPlant != curPlant)
        {
            if (highLightPlant != null) highLightPlant.HighLight(1f);
            highLightPlant = curPlant;
            if (highLightPlant != null) highLightPlant.HighLight(1.45f);
        }
        var curEq = GetGardenEquipment(mouseCell.x, mouseCell.y);
        if (highLightEquipment != curEq)
        {
            if (highLightEquipment != null) highLightEquipment.HighLight(1f);
            highLightEquipment = curEq;
            if (highLightEquipment != null) highLightEquipment.HighLight(1.45f);
        }
    }
private bool IsFreeBox(int theColumn, int theRow, PlantType thePlantType = (PlantType)(-1))
    {
        if (GetPlant(theColumn, theRow) != null || GetGardenEquipment(theColumn, theRow) != null)
            return false;
        var cell = new Vector3Int(theColumn, theRow, 0);
        if (freeBox != null && freeBox.HasTile(cell) == false && tilemap != null && tilemap.HasTile(cell) == false)
            return false;
        if ((int)thePlantType >= 0 && TypeMgr.IsWaterPlant(thePlantType) && !IsWaterBox(cell))
        {
            InGameText.Instance?.ShowText("水生植物需要种在水格中", 2f, -400f);
            return false;
        }
        return true;
    }
    public bool IsWaterBox(Vector3Int box) => waterBox != null && waterBox.HasTile(box);
    public bool IsWaterBox(int theColumn, int theRow) => IsWaterBox(new Vector3Int(theColumn, theRow, 0));
private void LoadEquipments()
    {
        if (TreasureData.equipmentData == null) return;
        for (int i = 0; i < TreasureData.equipmentData.Count; i++)
        {
            var eq = TreasureData.equipmentData[i];
            if (eq != null && eq.set)
                GardenEquipment.SetEquipment(this, eq);
        }
    }
private void LoadPlants()
    {
        if (TreasureData.treasureCards == null) return;
        var list = new List<TreasureCardData>(TreasureData.treasureCards);
        list.RemoveAll(c => c == null || !c.inGraden);
        for (int i = 0; i < list.Count; i++)
        {
            var cd = list[i];
            var plant = BigGardenPlant.CreatePlant(this, cd.thePlantType, cd.theColumn, cd.theRow);
            if (plant != null)
            {
                plant.data = cd;
                cd.LoadGarden(plant);
            }
        }
    }
private void MouseInputCheck()
    {
        MoveFrame();
        bool touchClickDown = false;
        bool touchClickUp = false;
        if (Input.touchCount == 1)
        {
            UnityEngine.Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began && !TouchSkillRouter.IsPointerOverUI(t.fingerId, t.position, out _))
                touchClickDown = true;
            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                touchClickUp = true;
        }
        if (Input.touchCount == 0 && Input.GetMouseButtonDown(1))
        {
            RightClick();
            return;
        }
        if ((touchClickUp || (Input.touchCount == 0 && Input.GetMouseButtonUp(0))) && framing)
        {
            SelectFrame();
            return;
        }
        if (!touchClickDown && !(Input.touchCount == 0 && Input.GetMouseButtonDown(0))) return;
        if (toolOnMouse != null)
        {
            var gp = GetPlant(mouseCell.x, mouseCell.y);
            var ge = GetGardenEquipment(mouseCell.x, mouseCell.y);
            if (gp != null) toolOnMouse.Use(gp);
            else if (ge != null) toolOnMouse.Use(ge);
            else toolOnMouse.PutDown();
            return;
        }
        if (plantOnMouse != null)
        {
            if (IsFreeBox(mouseCell.x, mouseCell.y, plantOnMouse.thePlantType))
                MovePlantByGlove(plantOnMouse, mouseCell.x, mouseCell.y);
            else
                RightClick();
            return;
        }
        if (equipmentOnMouse != null)
        {
            if (IsFreeBox(mouseCell.x, mouseCell.y))
                MoveEquipmentByGlove(equipmentOnMouse, mouseCell.x, mouseCell.y);
            else
                RightClick();
            return;
        }
        if (cardOnMouse != null && cardOnMouse.data != null)
        {
            if (IsFreeBox(mouseCell.x, mouseCell.y, cardOnMouse.data.thePlantType))
            {
                var bgp = BigGardenPlant.CreatePlant(this, cardOnMouse.data.thePlantType, mouseCell.x, mouseCell.y);
                if (bgp != null)
                {
                    cardOnMouse.data.inGraden = true;
                    cardOnMouse.data.theColumn = mouseCell.x;
                    cardOnMouse.data.theRow = mouseCell.y;
                    bgp.data = cardOnMouse.data;
                    cardOnMouse.data.LoadGarden(bgp);
                    Destroy(cardOnMouse.gameObject);
                    cardOnMouse = null;
                    SaveInfo.Instance?.SavePlayerData();
                    TreasureData.SaveLocalProgress();
                    GameAPP.PlaySound(SoundType.Plant);
                }
            }
            RightClick();
            return;
        }
        if (propCardOnMouse != null && propCardOnMouse.Check() && propCardOnMouse.data != null)
        {
            if (IsFreeBox(mouseCell.x, mouseCell.y))
            {
                propCardOnMouse.data.theColumn = mouseCell.x;
                propCardOnMouse.data.theRow = mouseCell.y;
                GardenEquipment.SetEquipment(this, propCardOnMouse.data);
                propCardOnMouse.UseOnce();
                GameAPP.PlaySound(SoundType.Plant);
                SaveInfo.Instance?.SavePlayerData();
                TreasureData.SaveLocalProgress();
            }
            RightClick();
            return;
        }
        var inspectPlant = GetPlant(mouseCell.x, mouseCell.y);
        var inspectEq = GetGardenEquipment(mouseCell.x, mouseCell.y);
        if (inspectPlant != null || inspectEq != null)
        {
            if (UIResourcesLoader.Push(UIType.PlantInfoMenu, out GardenPlantInfoMenu infoMenu) != null && infoMenu.window != null)
            {
                infoMenu.window.plant = inspectPlant;
                infoMenu.window.equipment = inspectEq;
                infoMenu.window.InitText();
            }
            return;
        }
        mouseStartCell = mouseCell;
        framing = true;
    }
private void MouseUpdate()
    {
        if (previewFollowMouse != null)
            previewFollowMouse.transform.position = mousePosition;
        if (previewOnWorld != null && tilemap != null)
            previewOnWorld.transform.position = tilemap.GetCellCenterWorld(new Vector3Int(mouseCell.x, mouseCell.y, 0));
        HighLightUpdate();
    }
private void MoveEquipmentByGlove(GardenEquipment equipment, int theColumn, int theRow)
    {
        if (equipment == null || equipment.data == null) return;
        equipments.Remove((equipment.data.theColumn, equipment.data.theRow));
        equipment.data.theColumn = theColumn;
        equipment.data.theRow = theRow;
        equipments[(theColumn, theRow)] = equipment;
        if (tilemap != null)
            equipment.transform.position = tilemap.GetCellCenterWorld(new Vector3Int(theColumn, theRow, 0));
        GameAPP.PlaySound(14);
        TreasureData.SaveLocalProgress();
        RightClick();
    }
private void MoveFrame()
    {
        if (!framing || frameRange == null || tilemap == null) return;
        mouseEndCell = mouseCell;
        Vector3 minW = tilemap.CellToWorld(new Vector3Int(Mathf.Min(mouseStartCell.x, mouseEndCell.x), Mathf.Min(mouseStartCell.y, mouseEndCell.y), 0));
        Vector3 maxW = tilemap.CellToWorld(new Vector3Int(Mathf.Max(mouseStartCell.x, mouseEndCell.x) + 1, Mathf.Max(mouseStartCell.y, mouseEndCell.y) + 1, 0));
        frameRange.SetActive(true);
        frameRange.transform.position = (minW + maxW) * 0.5f;
        frameRange.transform.localScale = new Vector3(Mathf.Max(0.1f, Mathf.Abs(maxW.x - minW.x)), Mathf.Max(0.1f, Mathf.Abs(maxW.y - minW.y)), 1f);
    }
private void MovePlantByGlove(BigGardenPlant plant, int theColumn, int theRow)
    {
        if (plant == null) return;
        plants.Remove((plant.theColumn, plant.theRow));
        plant.theColumn = theColumn;
        plant.theRow = theRow;
        if (plant.data != null)
        {
            plant.data.theColumn = theColumn;
            plant.data.theRow = theRow;
        }
        plants[(theColumn, theRow)] = plant;
        plant.transform.position = BigGardenPlant.GetPosition(this, theColumn, theRow);
        GameAPP.PlaySound(14);
        TreasureData.SaveLocalProgress();
        RightClick();
    }
private void RightClick()
    {
        if (toolOnMouse != null) toolOnMouse.PutDown();
        toolOnMouse = null;
        cardOnMouse = null;
        propCardOnMouse = null;
        plantOnMouse = null;
        equipmentOnMouse = null;
        framing = false;
        free = false;
        plantOnFrame.Clear();
        if (frameRange != null) frameRange.SetActive(false);
        if (previewFollowMouse != null) { Destroy(previewFollowMouse); previewFollowMouse = null; }
        if (previewOnWorld != null) { Destroy(previewOnWorld); previewOnWorld = null; }
    }
private void SelectFrame()
    {
        framing = false;
        if (frameRange != null) frameRange.SetActive(false);
        plantOnFrame.Clear();
        int minX = Mathf.Min(mouseStartCell.x, mouseEndCell.x);
        int maxX = Mathf.Max(mouseStartCell.x, mouseEndCell.x);
        int minY = Mathf.Min(mouseStartCell.y, mouseEndCell.y);
        int maxY = Mathf.Max(mouseStartCell.y, mouseEndCell.y);
        foreach (var kv in plants)
        {
            if (kv.Value != null && kv.Key.Item1 >= minX && kv.Key.Item1 <= maxX && kv.Key.Item2 >= minY && kv.Key.Item2 <= maxY)
                plantOnFrame.Add(kv.Value);
        }
    }
                public GameObject SetParticle(ParticleType particleType, Vector2 position)
    {
        var p = ParticleManager.Instance?.SetParticle(particleType, position, particleLayer);
        if (p == null) return null;
        if (p.TryGetComponent<SortingGroup>(out var sg))
            sg.sortingOrder = 10;
        p.transform.position = new Vector3(position.x, position.y, 0f);
        return p.gameObject;
    }
    private void SetPlantByCard(GardenCard card, int column, int row)
    {
        if (card != null && TryPlaceGardenCard(card.data, column, row))
            Destroy(card.gameObject);
    }

    internal bool TryPlaceGardenCard(TreasureCardData card, int column, int row)
    {
        if (card == null || card.inGraden || !IsFreeBox(column, row, card.thePlantType)) return false;
        var plant = BigGardenPlant.CreatePlant(this, card.thePlantType, column, row);
        if (plant == null) return false;
        int oldColumn = card.theColumn, oldRow = card.theRow, oldStage = card.stage;
        card.inGraden = true;
        card.theColumn = column;
        card.theRow = row;
        plant.data = card;
        card.LoadGarden(plant);
        if (!TreasureData.SaveLocalProgress())
        {
            card.inGraden = false;
            card.theColumn = oldColumn;
            card.theRow = oldRow;
            card.stage = oldStage;
            plants.Remove((column, row));
            plant.gameObject.SetActive(false);
            Destroy(plant.gameObject);
            return false;
        }
        GameAPP.PlaySound(22);
        return true;
    }

public ValueTuple<GameObject, GameObject> SetPreview(PlantType thePlantType)
    {
        if (previewFollowMouse != null) Destroy(previewFollowMouse);
        if (previewOnWorld != null) Destroy(previewOnWorld);
        previewFollowMouse = CreatePlant.SetPlantInAlmamac(mousePosition, (int)thePlantType);
        previewOnWorld = CreatePlant.SetPlantInAlmamac(mousePosition, (int)thePlantType);
        if (previewFollowMouse != null && previewFollowMouse.TryGetComponent<SortingGroup>(out var sg1))
        {
            sg1.sortingLayerName = "UI";
            sg1.sortingOrder = 51;
        }
        if (previewOnWorld != null && previewOnWorld.TryGetComponent<SortingGroup>(out var sg2))
        {
            sg2.sortingLayerName = "UI";
            sg2.sortingOrder = 50;
        }
        return (previewFollowMouse, previewOnWorld);
    }
public void SetPreview(EquipmentType equipmentType, int theLevel)
    {
        if (previewOnWorld != null) Destroy(previewOnWorld);
        previewOnWorld = GardenEquipment.SetEquipmentPreview(this, equipmentType);
        if (previewOnWorld != null && previewOnWorld.TryGetComponent<SortingGroup>(out var sg))
        {
            sg.sortingLayerName = "UI";
            sg.sortingOrder = 50;
        }
    }
private void SetPropByCard(PropCard card, int theColumn, int theRow)
    {
        if (card == null || !card.Check() || card.data == null) return;
        if (!IsFreeBox(theColumn, theRow)) return;
        card.data.theColumn = theColumn;
        card.data.theRow = theRow;
        GardenEquipment.SetEquipment(this, card.data);
        card.UseOnce();
        TreasureData.SaveLocalProgress();
        SaveInfo.Instance?.SavePlayerData();
        GameAPP.PlaySound(22);
    }
private void Update()
    {
        var session = GardenTouchSession.Current;
        if (session != null && session.BigGarden == this && session.IsHandlingBigGardenAction)
        {
            FlashUpdate();
            return;
        }
        if (Camera.main != null && tilemap != null)
        {
            if (Input.touchCount == 1)
            {
                UnityEngine.Touch t = Input.GetTouch(0);
                mousePosition = Camera.main.ScreenToWorldPoint(t.position);
                var cell = tilemap.WorldToCell(mousePosition);
                mouseCell = new Vector2Int(cell.x, cell.y);
                MouseInputCheck();
                MouseUpdate();
            }
            else if (Input.touchCount == 0)
            {
                mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                var cell = tilemap.WorldToCell(mousePosition);
                mouseCell = new Vector2Int(cell.x, cell.y);
                MouseInputCheck();
                MouseUpdate();
            }
        }
        FlashUpdate();
    }

private void Start()
    {
        LoadPlants();
        LoadEquipments();
    }
}

