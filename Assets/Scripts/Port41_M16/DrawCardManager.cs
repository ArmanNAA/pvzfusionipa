using System.Collections.Generic;
using TMPro;
using UnityEngine;
using PlantType = MixData.PlantType;

public class DrawCardManager : MonoBehaviour
{
    public static DrawCardManager Instance;
    public PlantType up;
    private const int PityCount = 90;
    private readonly List<PlantType> normalPool = new List<PlantType>();
    private List<PlantType> weakPool;
    private List<PlantType> strongPool;
    private int pullsSinceUltimate;
    private bool hasPulledUltimate;
    private string upName = "无";
    private float timer = 60f;
    private int displayedSecond = -1;
    private TextMeshProUGUI[] texts;

    private void Awake()
    {
        Instance = this;
        if (TryGetComponent<Board>(out var board) && GameAPP.theBoardType == (int)LevelType.Challenge
            && GameAPP.theBoardLevel == (int)ChallengeLevel.DrawCards)
        {
            board.theSun = 1500;
            board.boardTag.isSuperRandom = true;
            board.boardTag.enableAllTravelPlant = true;
            board.boardTag.disableSelectCard = true;
        }
        InitializePools();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void InitializePools()
    {
        if (normalPool.Count > 0) return;
        var registered = GameAPP.resourcesManager?.allPlants;
        if (registered != null)
        {
            foreach (var plant in registered)
            {
                int id = (int)plant;
                if (id < 0 || (id >= 350 && id < 500) || id == 1027 || id == 1060 || id == 1070
                    || id == 1120 || id == 1247 || Lawnf.IsUltiPlant(plant) || TypeMgr.IsWaterPlant(plant))
                    continue;
                normalPool.Add(plant);
            }
        }
        if (normalPool.Count == 0) normalPool.Add(PlantType.Peashooter);
        weakPool = TravelHelper.GetAllUltimatePlantTypes(false, true);
        strongPool = TravelHelper.GetAllUltimatePlantTypes(true, true);
        weakPool.RemoveAll(p => TypeMgr.IsWaterPlant(p));
        strongPool.RemoveAll(p => TypeMgr.IsWaterPlant(p));
    }

    public void BindHand(InitBoard setup)
    {
        var hud = InGameUI.Instance;
        if (hud == null || setup == null || InGameUIMgr.Instance == null) return;
        BindAction(setup, FunctionCardType.Extract_single, 100);
        BindAction(setup, FunctionCardType.Extract_ten, 900);
        if (hud.DrawCardsHead != null)
        {
            hud.DrawCardsHead.SetActive(true);
            texts = hud.DrawCardsHead.GetComponentsInChildren<TextMeshProUGUI>(true);
            UpdateText();
        }
    }

    private static void BindAction(InitBoard setup, FunctionCardType type, int price)
    {
        var hud = InGameUIMgr.Instance;
        CardUI action = null;
        foreach (var card in InGameUI.Instance.Cards)
            if (card is SpecialCard special && special.theCardType == type)
            {
                action = special;
                break;
            }
        if (action == null) action = setup.CreateCard(type, quick: true);
        if (action == null) return;
        action.theSeedCost = price;
        hud.AddCardToBank(action.gameObject);
        if (action.transform.childCount > 1 && action.transform.GetChild(1).TryGetComponent<TextMeshProUGUI>(out var label))
            label.text = price.ToString();
    }

    public List<PlantType> Pull(int count)
    {
        InitializePools();
        var results = new List<PlantType>(Mathf.Max(0, count));
        for (int i = 0; i < count; i++)
        {
            pullsSinceUltimate++;
            float rate = 0.02f + Mathf.Max(0, pullsSinceUltimate - 74) * 0.06f;
            if (pullsSinceUltimate >= PityCount || Random.value <= rate)
            {
                bool guaranteed = pullsSinceUltimate >= PityCount && !hasPulledUltimate;
                results.Add((guaranteed || Random.value <= 0.5f) && (int)up != 0 ? up : RandomUltimate());
                pullsSinceUltimate = 0;
                hasPulledUltimate = true;
            }
            else results.Add(normalPool[Random.Range(0, normalPool.Count)]);
        }
        UpdateText();
        return results;
    }

    private PlantType RandomUltimate()
    {
        var pool = strongPool.Count > 0 && (weakPool.Count == 0 || Random.value <= 0.5f) ? strongPool : weakPool;
        if (pool.Count == 0) pool = normalPool;
        return pool[Random.Range(0, pool.Count)];
    }

    public void SetUpPlant(PlantType upPlant)
    {
        up = upPlant;
        upName = AlmanacData.AlmanacDataLoader.GetPlantData(upPlant)?.name ?? upPlant.ToString();
        UpdateText();
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer += 90f;
            if (strongPool.Count > 0) SetUpPlant(strongPool[Random.Range(0, strongPool.Count)]);
        }
        if (Mathf.CeilToInt(timer) != displayedSecond) UpdateText();
    }

    private void UpdateText()
    {
        displayedSecond = Mathf.CeilToInt(timer);
        if (texts == null) return;
        string message = $"抽取次数：{pullsSinceUltimate}/{PityCount}\n当前up植物：{upName}\nup刷新倒计时：{displayedSecond}";
        foreach (var label in texts)
            if (label != null) label.text = message;
    }
}
