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
using UI;

public class BigGardenPlant : MonoBehaviour
{
    [Header("属性")]
    public PlantType thePlantType;
    public int theColumn;
    public int theRow;
    [Header("引用")]
    public GameObject bubble;
    public GameObject body;
    public Animator anim;
    public Garden garden;
    public SortingGroup sortingGroup;
    public TreasureCardData data;
    public List<SpriteRenderer> spriteRenderers = new List<SpriteRenderer>();
    [Header("培养属性")]
    public ToolType needTool;
    public bool satisfied;
    public long nextTime;
    public int stage;
    public int waterLevel;
    public int cultivateLevel;

    public BigGardenPlant()
    {
    }
    private void Awake()
    {
        stage = 1;
    }
    public static BigGardenPlant CreatePlant(Garden garden, PlantType thePlantType, int theColumn, int theRow)
    {
        if (garden == null) return null;
        var pos = GetPosition(garden, theColumn, theRow);
        GameObject prefab = GameAPP.plantPrefab[(int)thePlantType];
        GameObject bodyGo;
        if (prefab != null)
        {
            bodyGo = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity);
            var existingAnim = bodyGo.GetComponent<Animator>();
            if (existingAnim != null) existingAnim.SetFloat("Speed", UnityEngine.Random.Range(0.9f, 1.1f));
            foreach (var p in bodyGo.GetComponents<Plant>())
                UnityEngine.Object.Destroy(p);
        }
        else
        {
            bodyGo = new GameObject("GardenPlant_" + thePlantType);
            bodyGo.transform.position = pos;
        }

        var rootGo = new GameObject("plant");
        rootGo.transform.SetParent(garden.transform, false);
        rootGo.transform.position = pos;
        var bgp = rootGo.AddComponent<BigGardenPlant>();
        bgp.garden = garden;
        bgp.thePlantType = thePlantType;
        bgp.theColumn = theColumn;
        bgp.theRow = theRow;
        bgp.body = bodyGo;
        bgp.anim = bodyGo.GetComponent<Animator>();
        bodyGo.transform.SetParent(rootGo.transform, true);

        if (!bodyGo.TryGetComponent<SortingGroup>(out var sg))
            sg = bodyGo.AddComponent<SortingGroup>();
        sg.sortingOrder = 1;
        bgp.sortingGroup = sg;

        var key = (theColumn, theRow);
        if (garden.plants.TryGetValue(key, out var oldPlant) && oldPlant != null && oldPlant != bgp)
            UnityEngine.Object.Destroy(oldPlant.gameObject);
        garden.plants[key] = bgp;
        return bgp;
    }
    public void Cultivated(ToolType tool)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (tool != needTool || now < nextTime) return;
        satisfied = true;
        nextTime = now + UnityEngine.Random.Range(600, 1200);
        switch (tool)
        {
            case ToolType.WaterCan:
                waterLevel += UnityEngine.Random.Range(20, 30);
                if (waterLevel >= 100)
                {
                    waterLevel = 0;
                    needTool = stage < 3 ? ToolType.Fertilize : (ToolType)UnityEngine.Random.Range(2, 4);
                }
                nextTime = now + UnityEngine.Random.Range(10, 20);
                if (data != null) data.durability = Mathf.Min(data.durability + 1, data.maxDurability);
                GiveAward(ItemType.SilverCoin);
                break;
            case ToolType.Fertilize:
                stage = Mathf.Min(3, stage + 1);
                needTool = ToolType.WaterCan;
                StartCoroutine(Grow());
                if (data != null && data.maxDurability != 1)
                {
                    data.maxDurability += 20;
                    data.durability += 20;
                }
                GiveAward(ItemType.DiamondCoin);
                break;
            case ToolType.BugSpray:
            case ToolType.Phonograph:
                cultivateLevel += UnityEngine.Random.Range(10, 20);
                needTool = ToolType.WaterCan;
                if (data != null) data.durability = data.maxDurability;
                GiveAward(ItemType.GoldCoin);
                GiveAward(ItemType.GoldCoin);
                break;
        }
        GameAPP.PlaySound(tool == ToolType.Fertilize ? 117 : 97, .5f);
        if (data != null)
        {
            data.SaveFromGarden(this);
            TreasureData.SaveLocalProgress();
        }
        UpdateBubbleSprite();
    }
    private void DemandUpdae()
    {
        satisfied = DateTimeOffset.UtcNow.ToUnixTimeSeconds() < nextTime;
        bool show = !satisfied;
        if (bubble != null && bubble.activeSelf != show)
            bubble.SetActive(show);
        if (show && needTool == ToolType.WaterCan && TypeData.WaterPlants.Contains((int)thePlantType))
            Cultivated(ToolType.WaterCan);
    }
    public static Vector3 GetPosition(Garden garden, int theColumn, int theRow)
    {
        if (garden != null && garden.tilemap != null)
            return garden.tilemap.GetCellCenterWorld(new Vector3Int(theColumn, theRow, 0)) - new Vector3(0.2f, 0f, 0f);
        return new Vector3(theColumn - 0.2f, theRow, 0f);
    }
    private void GetSpriteRenderers(GameObject obj)
    {
        spriteRenderers.Clear();
        if (obj == null) return;
        foreach (var child in Lawnf.GetChilds(obj.transform))
        {
            if (child != null && child.TryGetComponent<SpriteRenderer>(out var sr))
                spriteRenderers.Add(sr);
        }
        if (spriteRenderers.Count == 0)
            spriteRenderers.AddRange(obj.GetComponentsInChildren<SpriteRenderer>(true));
    }
    private void GiveAward(ItemType itemType)
    {
        if (anim != null) anim.SetTrigger("UI");
        if (garden == null) return;
        var reward = CreateItem.SetMoney((Vector2)transform.position + Vector2.up, itemType, garden.transform, 1f);
        if (reward == null)
            MoneyInGarden.CollectTreasureCoin(itemType);
    }
    private IEnumerator Grow()
    {
        float targetScale = stage <= 1 ? 1f / 3f : (stage == 2 ? 2f / 3f : 1f);
        Vector3 startScale = transform.localScale;
        Vector3 endScale = Vector3.one * targetScale;
        float elapsed = 0f;
        const float duration = 0.45f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 cur = Vector3.Lerp(startScale, endScale, t);
            transform.localScale = cur;
            if (bubble != null && cur.x > 0.01f)
            {
                bubble.transform.localScale = Vector3.one / cur.x;
                bubble.transform.position = transform.position + Vector3.up;
            }
            yield return null;
        }
        transform.localScale = endScale;
        if (bubble != null)
        {
            bubble.transform.localScale = Vector3.one / targetScale;
            bubble.transform.position = transform.position + Vector3.up;
        }
    }
    public void HighLight(float light)
    {
        foreach (var sr in spriteRenderers)
        {
            if (sr != null)
                sr.color = Color.Lerp(Color.white, new Color(light, light, light, 1f), 0.5f);
        }
    }
    private void Start()
    {
        satisfied = DateTimeOffset.UtcNow.ToUnixTimeSeconds() < nextTime;
        GetSpriteRenderers(gameObject);
        var bubblePrefab = Resources.Load<GameObject>("garden/GeneralBubble");
        if (bubblePrefab != null)
        {
            bubble = UnityEngine.Object.Instantiate(bubblePrefab, transform);
            if (bubble.TryGetComponent<SortingGroup>(out var bsg))
                bsg.sortAtRoot = true;
            bubble.transform.position = transform.position + new Vector3(0f, 1f, 0f);
        }
        float s = stage <= 1 ? 1f / 3f : (stage == 2 ? 2f / 3f : 1f);
        transform.localScale = Vector3.Scale(transform.localScale == Vector3.zero ? Vector3.one : transform.localScale, Vector3.one * s);
        if (bubble != null && s > 0.01f)
            bubble.transform.localScale = Vector3.one / s;
        UpdateBubbleSprite();
    }
    private void Update()
    {
        DemandUpdae();
    }
    private void UpdateBubbleSprite()
    {
        if (bubble == null) return;
        int targetIdx = (int)needTool;
        for (int i = 0; i < bubble.transform.childCount; i++)
        {
            var child = bubble.transform.GetChild(i);
            if (child != null)
                child.gameObject.SetActive(i == targetIdx);
        }
    }
}
