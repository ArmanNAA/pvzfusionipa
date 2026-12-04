using System.Collections.Generic;
using System.Linq;
using GameLevel;
using GameLevel.IZ;
using UnityEngine;
using UnityEngine.UI;

public class IZZombieLibrary : MonoBehaviour
{
    private const int CardsPerPage = 63;
    private const float CardScale = .45f;

    public Transform grids;
    public GameObject page1;

    private void Awake()
    {
        InitCards();
    }

    public List<ZombieType> GetZombieTypes()
    {
        int number = GameAPP.theBoardLevel;
        IEnumerable<ZombieType> types = EvolutionZombieIndex.GetRegisteredIds().Select(id => (ZombieType)id);
        if (number != (int)IZlevel.Test && LevelManager.TryGetLevelData(LevelType.IZ, number, out var level))
        {
            var deck = level.PreselectCards_zombie ?? level.SpawnZombies;
            if (deck?.Count > 0) types = deck;
        }

        return types.Distinct().Where(type =>
        {
            int id = (int)type;
            return id >= 0 && (number > 12 || id < 14 || id > 20) && GameAPP.zombiePrefab[id] != null;
        }).ToList();
    }

    private void InitCards()
    {
        if (page1 == null || grids == null) return;
        var template = Resources.Load<GameObject>("items/ZombieCard");
        if (template == null || !template.TryGetComponent<IZECard>(out _)) return;

        var types = GetZombieTypes();
        var pages = new List<Transform> { page1.transform };
        for (int index = CardsPerPage; index < types.Count; index += CardsPerPage)
        {
            var page = Instantiate(page1, grids, false);
            page.name = $"Page{pages.Count + 1}";
            page.SetActive(false);
            pages.Add(page.transform);
        }

        var catalog = Resources.Load<GameObject>("ui/ingamemenu/ize/InGameUIIZE");
        var cards = catalog != null
            ? catalog.GetComponentsInChildren<IZECard>(true).GroupBy(card => card.theZombieType)
                .ToDictionary(group => group.Key, group => group.First())
            : new Dictionary<int, IZECard>();
        for (int index = 0; index < types.Count; index++)
        {
            int id = (int)types[index];
            var slot = new GameObject($"Zombie {id}", typeof(RectTransform));
            slot.transform.SetParent(pages[index / CardsPerPage], false);
            var card = Instantiate(template, slot.transform, false).GetComponent<IZECard>();
            card.theZombieType = id;
            if (cards.TryGetValue(id, out var authored))
                card.theZombieCost = authored.theZombieCost;
            else if (TypeConfiguration.TryGetZombieAsset(id, out var asset) && asset != null && asset.HasStats)
                card.theZombieCost = asset.Data.cost;
            if (card.transform.Find("Icon")?.GetComponent<Image>() is Image icon)
            {
                icon.sprite = EvolutionZombieIndex.GetPortrait(id);
                icon.preserveAspect = true;
                icon.rectTransform.sizeDelta = new Vector2(88f, 88f);
                icon.rectTransform.localScale = Vector3.one;
            }
            InGameHudControls.Pin(card.gameObject, slot.transform, new Vector2(.5f, .5f), Vector2.zero, CardScale);
            InGameHudControls.UseRootGraphic(card.gameObject);
        }
    }
}
