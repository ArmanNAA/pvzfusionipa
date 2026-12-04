using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GardenBagMenu : BaseMenu
{
    public Garden garden;
    public GameObject sampleGrid;
    public Transform pageHead;
    public int cardsInPage;

    private readonly List<GameObject> cards = new List<GameObject>();
    private List<TreasureCardData> inventory;
    private int page;

    protected override void Awake()
    {
        base.Awake();
        if (sampleGrid != null) sampleGrid.SetActive(false);
    }

    private void Start()
    {
        SetTreasureCards();
    }

    public void LastPage() => TurnPage(-1);
    public void NextPage() => TurnPage(1);

    private void TurnPage(int shift)
    {
        if (inventory == null || !UIModalInput.CanReceive(this)) return;
        int pageSize = Mathf.Max(1, cardsInPage);
        page = Mathf.Clamp(page + shift, 0, Mathf.Max(0, (inventory.Count - 1) / pageSize));
        DrawPage();
    }

    public GardenCard SetTreasureCard(TreasureCardData data, Transform parent)
    {
        if (data == null || parent == null) return null;
        var prefab = Resources.Load<GameObject>("ui/cards/prefab/GardenCard");
        if (prefab == null || !prefab.TryGetComponent<GardenCard>(out _)) return null;
        var card = Instantiate(prefab, parent, false).GetComponent<GardenCard>();
        card.data = data;
        card.garden = garden;
        if (card.text != null) card.text.text = AlmanacMgr.GetPlantName((int)data.thePlantType);
        var preview = GameAPP.prePlantPrefab[(int)data.thePlantType];
        if (card.image != null && preview != null)
            card.image.sprite = preview.GetComponentInChildren<SpriteRenderer>(true)?.sprite;
        var button = card.GetComponent<Button>();
        if (button == null)
        {
            button = card.gameObject.AddComponent<Button>();
        }
        button.targetGraphic = card.GetComponent<Graphic>();
        if (button.targetGraphic == null)
        {
            var hit = card.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            button.targetGraphic = hit;
        }
        UISafeAreaAdapter.EnsureTouchTarget(button.targetGraphic);
        button.onClick.AddListener(() =>
        {
            var session = GardenTouchSession.Current;
            if (!UIModalInput.CanReceive(this) || session == null || session.BigGarden == null
                || (garden != null && session.BigGarden != garden) || data.inGraden
                || TreasureData.treasureCards?.Contains(data) != true) return;
            session.SelectBagCard(data);
            PopMenu();
        });
        card.gameObject.SetActive(true);
        return card;
    }

    private void DrawPage()
    {
        foreach (var card in cards)
        {
            card.SetActive(false);
            Destroy(card);
        }
        cards.Clear();
        if (sampleGrid == null || inventory == null) return;
        var grid = Instantiate(sampleGrid, sampleGrid.transform.parent, false);
        grid.SetActive(true);
        cards.Add(grid);
        int pageSize = Mathf.Max(1, cardsInPage);
        for (int i = page * pageSize; i < Mathf.Min(inventory.Count, (page + 1) * pageSize); i++)
            SetTreasureCard(inventory[i], grid.transform);
    }

        private void SetTreasureCards()
    {
        if (inventory == null)
        {
            TreasureData.LoadLocalProgress();
            inventory = (TreasureData.treasureCards ?? new List<TreasureCardData>())
                .FindAll(card => card != null && !card.inGraden);
        }
        cards.RemoveAll(c => c == null);
        DrawPage();
        GameAPP.PlaySound(19);
    }
}
