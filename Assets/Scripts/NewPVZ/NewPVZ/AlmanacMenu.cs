using System;
using System.Collections.Generic;
using System.Linq;
using NewPVZ.GameLevel;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewPVZ
{
    public sealed class AlmanacMenu : BaseMenu
    {
        private sealed class Entry
        {
            public PlantDataAsset plant;
            public ZombieDataAsset zombie;
            public IReadOnlyList<PlantFusionRecipes.Recipe> recipes;
            public Sprite portrait;
            public string name;
            public bool unlocked;
            public AlmanacEntry tile;
        }

        private enum PlantFilter
        {
            All = 0,
            Basic = 1,
            Fusion = 2,
        }

        private static readonly Color inactiveButtonColor = new Color32(217, 190, 153, 255);

        [Header("页面与筛选")]
        [SerializeField] private RectTransform page;
        [SerializeField] private Image pageArt;
        [SerializeField] private Sprite plantPage;
        [SerializeField] private Sprite zombiePage;
        [SerializeField] private RectTransform pageTitle;
        [SerializeField] private float plantTitleCenter = 72f;
        [SerializeField] private float zombieTitleCenter = 80f;
        [SerializeField] private TheButton plantTab;
        [SerializeField] private TheButton zombieTab;
        [SerializeField] private TheButton back;
        [SerializeField] private GameObject plantFilters;
        [SerializeField] private TheButton allPlants;
        [SerializeField] private TheButton basicPlants;
        [SerializeField] private TheButton fusionPlants;
        [SerializeField] private TextMeshProUGUI catalogSummary;

        [Header("卡牌")]
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private GridLayoutGroup grid;
        [SerializeField] private AlmanacEntry entryTemplate;
        [SerializeField] private Vector2 plantCardSize;
        [SerializeField] private Vector2 zombieCardSize;

        [Header("详情")]
        [SerializeField] private Image previewGround;
        [SerializeField] private Sprite plantGround;
        [SerializeField] private Sprite zombieGround;
        [SerializeField] private RectTransform previewAnchor_plant;
        [SerializeField] private RectTransform previewAnchor_zombie;
        [SerializeField] private TextMeshProUGUI entryName;
        [SerializeField] private TextMeshProUGUI entryStatus;
        [SerializeField] private TextMeshProUGUI description;
        [SerializeField] private TextMeshProUGUI[] statLabels;
        [SerializeField] private TextMeshProUGUI[] statValues;
        [SerializeField] private GameObject recipePanel;
        [SerializeField] private TheButton firstMaterial;
        [SerializeField] private TheButton secondMaterial;
        [SerializeField] private TheButton relatedFusions;
        [SerializeField] private TextMeshProUGUI relatedLabel;
        [SerializeField] private Image firstMaterialPreview;
        [SerializeField] private Image secondMaterialPreview;
        [SerializeField] private TextMeshProUGUI firstMaterialName;
        [SerializeField] private TextMeshProUGUI secondMaterialName;
        [SerializeField] private TextMeshProUGUI recipeOperator;
        [SerializeField] private TextMeshProUGUI recipeOrder;

        private readonly List<Entry> plants = new List<Entry>();
        private readonly List<Entry> zombies = new List<Entry>();
        private Entry selectedPlant;
        private Entry selectedZombie;
        private Entry displayedEntry;
        private GameObject previewModel;
        private PlantFilter plantFilter;
        private PlantType? relatedMaterial;
        private bool showingZombies;

        public override void BindingButtons()
        {
            plantTab?.onClick?.AddListener(() => ShowPage(false));
            zombieTab?.onClick?.AddListener(() => ShowPage(true));
            back?.onClick?.AddListener(Close);
            allPlants?.onClick?.AddListener(() => ShowPlants(PlantFilter.All));
            basicPlants?.onClick?.AddListener(() => ShowPlants(PlantFilter.Basic));
            fusionPlants?.onClick?.AddListener(() => ShowPlants(PlantFilter.Fusion));
            firstMaterial?.onClick?.AddListener(() =>
            {
                if (displayedEntry?.recipes != null && displayedEntry.recipes.Count > 0)
                    OpenMaterial(displayedEntry.recipes[0].incoming);
            });
            secondMaterial?.onClick?.AddListener(() =>
            {
                if (displayedEntry?.recipes != null && displayedEntry.recipes.Count > 0)
                    OpenMaterial(displayedEntry.recipes[0].existing);
            });
            relatedFusions?.onClick?.AddListener(() =>
            {
                if (displayedEntry?.plant != null)
                    ShowPlants(PlantFilter.All, displayedEntry.plant.thePlantType);
            });
        }

        public override void OnEnter()
        {
            ResizePage();
            BuildCatalog();
            ShowPage(false);
        }

        private void Update()
        {
            if (GameAPP.UIManager != null && GameAPP.UIManager.Current == this && Input.GetKeyDown(KeyCode.Escape))
            {
                GameAPP.audioManager?.PlaySound(SoundType.Tap2);
                Close();
            }
        }

        private void Close()
        {
            if (GameAPP.UIManager != null && GameAPP.UIManager.Current == this)
                GameAPP.UIManager.Pop();
            gameObject.SetActive(false);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (page != null)
                ResizePage();
        }

        private void ResizePage()
        {
            RectTransform rootRect = transform as RectTransform;
            if (rootRect == null || page == null) return;
            Rect rect = rootRect.rect;
            Vector2 size = page.sizeDelta;
            if (size.x <= 0f || size.y <= 0f) return;
            float scale = Mathf.Min(rect.width / size.x, rect.height / size.y);
            page.localScale = new Vector3(scale, scale, 1f);
        }

        private void BuildCatalog()
        {
            if (plants.Count > 0 || zombies.Count > 0) return;

            DaytimeProgress progress = GameAPP.levelManager?.Progress;
            if (progress == null) return;

            if (entryTemplate != null)
                entryTemplate.gameObject.SetActive(false);

            foreach (PlantType basePlant in progress.BasePlantCatalog)
                AddPlant(basePlant, null, progress.IsBaseUnlocked(basePlant));

            HashSet<PlantType> seenResults = new HashSet<PlantType>();
            foreach (PlantFusionRecipes.Recipe recipe in progress.GetRecipes())
            {
                if (!seenResults.Add(recipe.result)) continue;
                IReadOnlyList<PlantFusionRecipes.Recipe> routes = progress.GetRecipeRoutes(recipe.result);
                AddPlant(recipe.result, routes, progress.IsRecipeUnlocked(recipe.result));
            }

            if (EntityManager.Instance?.zombieDatas != null)
            {
                foreach (KeyValuePair<ZombieType, ZombieDataAsset> pair in EntityManager.Instance.zombieDatas.OrderBy(p => p.Key))
                {
                    ZombieDataAsset data = pair.Value;
                    if (data == null) continue;
                    Sprite portrait = null;
                    EntityManager.Instance.zombiePreviews?.TryGetValue(pair.Key, out portrait);
                    string zName = string.IsNullOrEmpty(data.displayName) ? pair.Key.ToString() : data.displayName;
                    Entry entry = new Entry
                    {
                        zombie = data,
                        portrait = portrait,
                        name = zName,
                        unlocked = true,
                    };
                    zombies.Add(entry);
                    AddTile(entry);
                }
            }
        }

        private void AddPlant(PlantType plant, IReadOnlyList<PlantFusionRecipes.Recipe> recipes, bool unlocked)
        {
            PlantDataAsset data = null;
            EntityManager.Instance?.plantDatas?.TryGetValue(plant, out data);
            if (data == null) return;

            Sprite portrait = null;
            EntityManager.Instance?.plantPreviews?.TryGetValue(plant, out portrait);

            Entry entry = new Entry
            {
                plant = data,
                recipes = recipes,
                portrait = portrait,
                name = FusionRecipeDisplay.GetPlantName(plant),
                unlocked = unlocked,
            };
            plants.Add(entry);
            AddTile(entry);
        }

        private void AddTile(Entry entry)
        {
            if (entryTemplate == null || grid == null) return;
            AlmanacEntry tile = Instantiate(entryTemplate, grid.transform, false);
            tile.name = entry.name;
            tile.gameObject.SetActive(true);
            tile.Show(entry.name, entry.portrait, entry.unlocked, () => SelectEntry(entry));
            entry.tile = tile;
        }

        private void ShowPage(bool zombiesPage)
        {
            showingZombies = zombiesPage;
            if (pageArt != null)
                pageArt.sprite = zombiesPage ? zombiePage : plantPage;
            if (previewGround != null)
                previewGround.sprite = zombiesPage ? zombieGround : plantGround;
            if (pageTitle != null)
                pageTitle.anchoredPosition = new Vector2(0f, -(zombiesPage ? zombieTitleCenter : plantTitleCenter));

            MarkSelected(plantTab, !zombiesPage);
            MarkSelected(zombieTab, zombiesPage);

            if (plantFilters != null)
                plantFilters.SetActive(!zombiesPage);
            if (entryStatus != null)
                entryStatus.gameObject.SetActive(!zombiesPage);

            if (grid != null)
            {
                grid.constraintCount = zombiesPage ? 4 : 5;
                grid.cellSize = zombiesPage ? zombieCardSize : plantCardSize;
            }

            RefreshCatalog();
        }

        private void ShowPlants(PlantFilter filter, PlantType? material = null)
        {
            plantFilter = filter;
            relatedMaterial = material;
            if (showingZombies)
                ShowPage(false);
            else
                RefreshCatalog();
        }

        private void RefreshCatalog()
        {
            foreach (Entry entry in plants)
            {
                if (entry.tile != null)
                    entry.tile.gameObject.SetActive(!showingZombies && MatchesPlantFilter(entry));
            }
            foreach (Entry entry in zombies)
            {
                if (entry.tile != null)
                    entry.tile.gameObject.SetActive(showingZombies);
            }

            if (scroll != null && scroll.content != null)
                scroll.content.anchoredPosition = Vector2.zero;

            if (!showingZombies)
            {
                MarkSelected(allPlants, plantFilter == PlantFilter.All && !relatedMaterial.HasValue);
                MarkSelected(basicPlants, plantFilter == PlantFilter.Basic && !relatedMaterial.HasValue);
                MarkSelected(fusionPlants, plantFilter == PlantFilter.Fusion && !relatedMaterial.HasValue);

                List<Entry> visible = plants.Where(e => e.tile != null && e.tile.gameObject.activeSelf).ToList();
                int unlockedCount = visible.Count(e => e.unlocked);
                string prefix = relatedMaterial.HasValue
                    ? FusionRecipeDisplay.GetPlantName(relatedMaterial.Value) + "  ·  "
                    : string.Empty;
                if (catalogSummary != null)
                    catalogSummary.text = string.Format("{0}{1} / {2} 已解锁", prefix, unlockedCount, visible.Count);

                if (selectedPlant == null || !visible.Contains(selectedPlant))
                    selectedPlant = visible.FirstOrDefault();
                SelectEntry(selectedPlant);
            }
            else
            {
                if (catalogSummary != null)
                    catalogSummary.text = string.Format("共 {0} 种僵尸", zombies.Count);

                if (selectedZombie == null || !zombies.Contains(selectedZombie))
                    selectedZombie = zombies.FirstOrDefault();
                SelectEntry(selectedZombie);
            }
        }

        private static void MarkSelected(TheButton button, bool selected)
        {
            if (button == null) return;
            Image img = button.GetComponent<Image>();
            if (img != null)
                img.color = selected ? Color.white : inactiveButtonColor;
        }

        private bool MatchesPlantFilter(Entry entry)
        {
            if (relatedMaterial.HasValue)
                return UsesMaterial(entry, relatedMaterial.Value);
            return plantFilter switch
            {
                PlantFilter.Basic => entry.recipes == null,
                PlantFilter.Fusion => entry.recipes != null,
                _ => true,
            };
        }

        private static bool UsesMaterial(Entry entry, PlantType plant)
        {
            return entry.recipes != null && entry.recipes.Any(r => r.UsesMaterial(plant));
        }

        private void SelectEntry(Entry entry)
        {
            if (displayedEntry?.tile != null)
                displayedEntry.tile.SetSelected(false);

            displayedEntry = entry;
            if (!showingZombies) selectedPlant = entry;
            else selectedZombie = entry;

            if (entry != null)
            {
                if (entry.tile != null) entry.tile.SetSelected(true);
                GameAPP.audioManager?.PlaySound(SoundType.Tap, 0.5f);
            }

            ShowPreview(entry);

            if (entry == null)
            {
                if (entryName != null) entryName.text = string.Empty;
                if (entryStatus != null) entryStatus.text = string.Empty;
                if (description != null) description.text = string.Empty;
                if (recipePanel != null) recipePanel.SetActive(false);
                if (relatedFusions != null) relatedFusions.gameObject.SetActive(false);
                for (int i = 0; i < (statLabels?.Length ?? 0); i++)
                    SetStat(i, null, null);
                return;
            }

            if (entry.plant != null)
                ShowPlantDetails(entry);
            else if (entry.zombie != null)
                ShowZombieDetails(entry.zombie);
        }

        private void ShowPreview(Entry entry)
        {
            if (previewModel != null)
            {
                Destroy(previewModel);
                previewModel = null;
            }
            if (entry == null) return;

            if (entry.plant != null && previewAnchor_plant != null)
                previewModel = EntityManager.Instance?.SetPlantInAlmanac(entry.plant.thePlantType, previewAnchor_plant);
            else if (entry.zombie != null && previewAnchor_zombie != null)
                previewModel = EntityManager.Instance?.SetZombieInAlmanac(entry.zombie.theZombieType, previewAnchor_zombie);
        }

        private void ShowPlantDetails(Entry entry)
        {
            PlantDataAsset data = entry.plant;
            bool isFusion = entry.recipes != null && entry.recipes.Count > 0;
            if (entryStatus != null)
            {
                entryStatus.text = (isFusion ? "融合植物" : "基础植物") + (entry.unlocked ? "  ·  已解锁" : "  ·  未解锁");
            }
            if (entryName != null) entryName.text = entry.name;
            if (description != null) description.text = data.almanacDescription;

            HealthComponent health = data.entityComponents?.OfType<HealthComponent>().FirstOrDefault();
            ShootComponent shooter = data.entityComponents?.OfType<ShootComponent>().FirstOrDefault();
            DamageComponent damage = data.entityComponents?.OfType<DamageComponent>().FirstOrDefault();
            ExplosionComponent explosion = data.entityComponents?.OfType<ExplosionComponent>().FirstOrDefault();
            ProduceComponent produce = data.entityComponents?.OfType<ProduceComponent>().FirstOrDefault();

            SetStat(0, "阳光", data.cost.ToString());
            SetStat(1, "冷却", string.Format("{0:0.##} 秒", data.cd));
            SetStat(2, "生命值", health != null ? health.Health.ToString("0.##") : "—");

            if (shooter != null)
            {
                SetStat(3, "伤害", string.Format("{0:0.##}", shooter.shootDamage));
            }
            else if (damage != null)
            {
                SetStat(3, "伤害", string.Format("{0:0.##}", damage.attackDamage));
            }
            else if (explosion != null)
            {
                float dmgVal = explosion.shotDamageMultiplier > 0f
                    ? (shooter?.shootDamage ?? 0f) * explosion.shotDamageMultiplier
                    : 1800f;
                SetStat(3, "爆炸伤害", string.Format("{0:0.##}", dmgVal));
            }
            else
            {
                SetStat(3, null, null);
            }

            if (produce != null)
                SetStat(4, "阳光产量", string.Format("{0}阳光/{1:0.##}秒", produce.produceCount * produce.produceCost, produce.produceInterval));
            else
                SetStat(4, null, null);

            if (recipePanel != null)
                recipePanel.SetActive(isFusion);

            if (isFusion)
            {
                PlantFusionRecipes.Recipe main = entry.recipes[0];
                if (recipeOperator != null)
                    recipeOperator.text = main.unordered ? "+" : "→";

                if (recipeOrder != null)
                {
                    if (entry.recipes.Count > 1)
                    {
                        IEnumerable<string> alt = entry.recipes.Skip(1).Select(FusionRecipeDisplay.GetMaterials);
                        recipeOrder.text = "或 " + string.Join(" / ", alt);
                    }
                    else
                    {
                        recipeOrder.text = main.unordered ? "材料顺序可互换" : "手持左侧植物，种到右侧植物上";
                    }
                }

                ShowMaterial(main.incoming, firstMaterialPreview, firstMaterialName);
                ShowMaterial(main.existing, secondMaterialPreview, secondMaterialName);
            }

            int relatedCount = plants.Count(e => UsesMaterial(e, data.thePlantType));
            if (relatedFusions != null)
            {
                relatedFusions.gameObject.SetActive(relatedCount > 0);
                if (relatedLabel != null)
                    relatedLabel.text = string.Format("查看相关融合（{0}）", relatedCount);

                RectTransform relatedRect = relatedFusions.transform as RectTransform;
                if (relatedRect != null)
                {
                    Vector2 pos = relatedRect.anchoredPosition;
                    pos.y = isFusion ? -754f : -568f;
                    relatedRect.anchoredPosition = pos;
                }
            }
        }

        private void ShowZombieDetails(ZombieDataAsset data)
        {
            if (entryName != null) entryName.text = data.displayName;
            if (description != null) description.text = data.almanacDescription;

            HealthComponent health = data.entityComponents?.OfType<HealthComponent>().FirstOrDefault();
            float armorSum = data.entityComponents?.OfType<ArmorComponent>().Sum(a => a.maxHealth) ?? 0f;
            DamageComponent damage = data.entityComponents?.OfType<DamageComponent>().FirstOrDefault();

            SetStat(0, "生命值", string.Format("{0:0.##}", health != null ? health.Health : 0f));
            SetStat(1, "防具耐久", armorSum > 0f ? string.Format("{0:0.##}", armorSum) : "—");
            SetStat(2, "伤害", damage != null ? damage.attackDamage.ToString("0.##") : "—");
            SetStat(3, null, null);
            SetStat(4, null, null);

            if (recipePanel != null) recipePanel.SetActive(false);
            if (relatedFusions != null) relatedFusions.gameObject.SetActive(false);
        }

        private void SetStat(int index, string label, string value)
        {
            if (statLabels == null || statValues == null || index < 0 || index >= statLabels.Length || index >= statValues.Length)
                return;
            bool show = !string.IsNullOrEmpty(label);
            if (statLabels[index] != null)
            {
                statLabels[index].gameObject.SetActive(show);
                if (show) statLabels[index].text = label;
            }
            if (statValues[index] != null)
            {
                statValues[index].gameObject.SetActive(show);
                if (show) statValues[index].text = value ?? "—";
            }
        }

        private void ShowMaterial(PlantType plant, Image image, TextMeshProUGUI label)
        {
            Sprite sprite = null;
            EntityManager.Instance?.plantPreviews?.TryGetValue(plant, out sprite);
            if (image != null)
            {
                image.sprite = sprite;
                image.enabled = sprite != null;
            }
            if (label != null)
                label.text = FusionRecipeDisplay.GetPlantName(plant);
        }

        private void OpenMaterial(PlantType plant)
        {
            Entry target = plants.Find(e => e.plant != null && e.plant.thePlantType == plant);
            if (target == null) return;
            plantFilter = PlantFilter.All;
            relatedMaterial = null;
            selectedPlant = target;
            ShowPage(false);
        }
    }
}
