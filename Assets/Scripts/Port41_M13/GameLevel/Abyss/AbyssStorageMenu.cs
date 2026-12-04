using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

namespace GameLevel.Abyss
{
    public class AbyssStorageMenu : BaseMenu
    {
        public TheCard cardPrefab;
        public GameObject cardContainerPrefab;
        public RectTransform scrollLayout;
        public RectTransform content;
        public TextMeshProUGUI ticketText;
        public TextMeshProUGUI tips;
        public List<RectTransform> containers = new List<RectTransform>();
        public bool removeMode;
        public Toggle removeToggle;
        public TheButton switchReinforceButton;
        public GameObject reinforceTitle;
        public TheCard reinforceCard;
        public TheButton healthButton;
        public TextMeshProUGUI healthInfo;
        public TheButton speedButton;
        public TextMeshProUGUI speedInfo;
        public TheButton damageButton;
        public TextMeshProUGUI damageInfo;
        private readonly List<TheCard> cards = new List<TheCard>();
        private PlantType? toReinforce;
        public ModeInventoryPanel Browser { get; private set; }
        public bool ReinforceMode => reinforceTitle != null && reinforceTitle.activeSelf;
        public List<TheCard> AvaliableCards => cards.Where(a => a != null && toReinforce.HasValue && a.thePlantType == toReinforce.Value).ToList();

        protected override void Awake()
        {
            base.Awake();
            var scroll = GetComponentInChildren<ScrollRect>(true);
            if (content == null && scroll != null) content = scroll.content;
            if (content != null)
            {
                foreach (Transform sample in content) sample.gameObject.SetActive(false);
                if (content.TryGetComponent<GridLayoutGroup>(out var grid))
                    grid.constraint = GridLayoutGroup.Constraint.Flexible;
            }
            PositionFooter();
            InitReinforceButtons();
            LoadInventory();
        }

        private void PositionFooter()
        {
            if (ticketText != null)
            {
                PlaceFooter(ticketText.rectTransform, new Vector2(115f, -499f), new Vector2(450f, 60f));
                FitFooterText(ticketText);
            }
            if (removeToggle != null)
            {
                removeToggle.SetIsOnWithoutNotify(removeMode);
                removeToggle.onValueChanged.RemoveAllListeners();
                removeToggle.onValueChanged.AddListener(SetRemoveMode);
                PlaceFooter((RectTransform)removeToggle.transform, new Vector2(640f, -499f), new Vector2(560f, 60f));
                foreach (var label in removeToggle.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    var rect = label.rectTransform;
                    rect.anchorMin = new Vector2(0.14f, 0f);
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = new Vector2(-12f, 0f);
                    FitFooterText(label);
                }
            }
        }

        private static void PlaceFooter(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void FitFooterText(TextMeshProUGUI text)
        {
            text.enableAutoSizing = true;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = Mathf.Min(16f, text.fontSize);
        }

        public override void OnBackEnter() => LoadInventory();

        private void LoadInventory()
        {
            var data = AbyssManager.Data ?? EvolutionModeSaves.Current.LoadAbyss();
            var plants = data.currentPlants ?? new List<PlantType>();
            foreach (var container in containers)
            {
                if (container == null) continue;
                container.gameObject.SetActive(false);
                Destroy(container.gameObject);
            }
            containers.Clear();
            cards.Clear();
            foreach (var plant in plants) AddInventoryCard(plant);
            if (ticketText != null)
                ticketText.text = $"木质 {data.woodenTicket}   白银 {data.silverTicket}   黄金 {data.goldTicket}   钻石 {data.diamondTicket}";
            if (ReinforceMode) RefreshReinforceSelection(plants);
        }

        private void AddInventoryCard(PlantType plant)
        {
            if (content == null) return;
            var slot = cardContainerPrefab != null ? Instantiate(cardContainerPrefab, content, false) : null;
            var card = slot != null ? slot.GetComponentInChildren<TheCard>(true) : null;
            if (card == null && cardPrefab != null)
                card = Instantiate(cardPrefab, slot != null ? slot.transform : content, false);
            if (card == null)
            {
                if (slot != null) Destroy(slot);
                return;
            }
            containers.Add((RectTransform)(slot != null ? slot.transform : card.transform));
            cards.Add(card);
            card.SetIcon(plant);
            card.SetBg();
            card.clickEvent = null;
            if (card.TryGetComponent<Graphic>(out var surface))
            {
                if (!card.TryGetComponent<Button>(out var button)) button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = surface;
                button.transition = Selectable.Transition.None;
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(() =>
                {
                    if (UIModalInput.CanReceive(button)) OnEntrySelected(plant);
                });
                InGameHudControls.UseRootGraphic(card.gameObject);
                // Cards touch their neighbours, so only the visual card area claims a tap.
                surface.raycastPadding = Vector4.zero;
            }
            card.gameObject.SetActive(true);
            if (slot != null) slot.SetActive(true);
        }

        private void OnEntrySelected(PlantType plantType)
        {
            if (removeMode)
            {
                RemoveOwnedCard(plantType);
                return;
            }

            if (ReinforceMode)
            {
                toReinforce = plantType;
                UpdateReinforceText(plantType);
                GameAPP.PlaySound(29, 0.5f, 1.0f);
            }
        }

        private void SetRemoveMode(bool active)
        {
            removeMode = active;
            if (removeToggle != null) removeToggle.SetIsOnWithoutNotify(active);
            if (active && reinforceTitle != null) reinforceTitle.SetActive(false);
        }

        public void InitReinforceButtons()
        {
            if (reinforceTitle != null) reinforceTitle.SetActive(false);
            BindButton(switchReinforceButton, SwitchReinforceMode);
            BindButton(healthButton, DoHealth);
            BindButton(speedButton, DoSpeed);
            BindButton(damageButton, DoDamage);
        }

        private static void BindButton(TheButton button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null) return;
            if (button.theEvent == null) button.theEvent = new UnityEngine.Events.UnityEvent();
            button.theEvent.RemoveAllListeners();
            button.theEvent.AddListener(action);
        }

        public void SwitchReinforceMode()
        {
            if (reinforceTitle == null || !UIModalInput.CanReceive(this)) return;
            bool active = !ReinforceMode;
            if (active) SetRemoveMode(false);
            reinforceTitle.SetActive(active);
            if (active) RefreshReinforceSelection(AbyssManager.Data?.currentPlants);
        }

        private void RefreshReinforceSelection(List<PlantType> plants)
        {
            if (plants != null && plants.Count > 0)
            {
                if (!toReinforce.HasValue || !plants.Contains(toReinforce.Value))
                    toReinforce = plants[0];
                UpdateReinforceText(toReinforce.Value);
                return;
            }
            toReinforce = null;
            if (reinforceCard != null) reinforceCard.gameObject.SetActive(false);
            if (healthInfo != null) healthInfo.text = string.Empty;
            if (speedInfo != null) speedInfo.text = string.Empty;
            if (damageInfo != null) damageInfo.text = string.Empty;
            SetStatButtonsInteractable(false);
        }

        private void SetStatButtonsInteractable(bool interactable)
        {
            if (healthButton != null) healthButton.Interactable = interactable;
            if (speedButton != null) speedButton.Interactable = interactable;
            if (damageButton != null) damageButton.Interactable = interactable;
        }

        public ReinforceData GetReinforceData(PlantType plantType)
        {
            var data = AbyssManager.Data;
            if (data == null) return null;
            data.reinforceDatas ??= new List<ReinforceData>();
            var existing = data.reinforceDatas.FirstOrDefault(r => r != null && r.thePlantType == plantType);
            if (existing == null)
            {
                existing = new ReinforceData { thePlantType = plantType };
                data.reinforceDatas.Add(existing);
            }
            return existing;
        }

        public void UpdateReinforceText(PlantType plantType)
        {
            toReinforce = plantType;
            var rd = GetReinforceData(plantType);
            if (rd == null) return;
            SetStatButtonsInteractable(true);
            if (reinforceCard != null)
            {
                reinforceCard.gameObject.SetActive(true);
                reinforceCard.thePlantType = plantType;
                reinforceCard.SetIcon(plantType);
                reinforceCard.SetBg();
            }
            if (healthInfo != null)
                healthInfo.text = FormatReinforceInfo(rd.healthLevel, rd.Health);
            if (speedInfo != null)
                speedInfo.text = FormatReinforceInfo(rd.speedLevel, rd.Speed);
            if (damageInfo != null)
                damageInfo.text = FormatReinforceInfo(rd.damageLevel, rd.Damage);
        }

        private static string FormatReinforceInfo(int level, float bonus)
        {
            if (level >= ReinforceData.MaxReinforceLevel)
                return $"强化等级：{level}/{ReinforceData.MaxReinforceLevel}\n强化加成：{bonus * 100f:0}%\n已满级";
            int cost = level * ReinforceData.CostMultiplier + 1;
            return $"强化等级：{level}/{ReinforceData.MaxReinforceLevel}\n强化加成：{bonus * 100f:0}%\n消耗：对应卡牌{cost}张";
        }

        public void DoHealth() => TryUpgradeStat(0);
        public void DoSpeed() => TryUpgradeStat(1);
        public void DoDamage() => TryUpgradeStat(2);

        private void TryUpgradeStat(int statKind)
        {
            if (!ReinforceMode || !UIModalInput.CanReceive(this)) return;
            if (!toReinforce.HasValue)
            {
                InGameText.Instance?.ShowText("请先选择需要强化的植物卡牌", 2f, -400f);
                return;
            }
            var data = AbyssManager.Data;
            if (data == null) return;
            var rd = GetReinforceData(toReinforce.Value);
            if (rd == null) return;
            int level = statKind == 0 ? rd.healthLevel : statKind == 1 ? rd.speedLevel : rd.damageLevel;
            if (level >= ReinforceData.MaxReinforceLevel)
            {
                InGameText.Instance?.ShowText("该属性已强化至上限", 2f, -400f);
                return;
            }
            int cost = level * ReinforceData.CostMultiplier + 1;
            int have = data.currentPlants != null ? data.currentPlants.Count(p => p == toReinforce.Value) : 0;
            if (have < cost)
            {
                InGameText.Instance?.ShowText($"对应植物卡牌不足（需要 {cost} 张，当前 {have} 张）", 2f, -400f);
                GameAPP.PlaySound(26, 0.5f, 1.0f);
                return;
            }
            var owned = data.currentPlants;
            var before = owned.ToArray();
            for (int i = 0; i < cost; i++)
                owned.Remove(toReinforce.Value);
            SetStatLevel(rd, statKind, level + 1);
            if (!EvolutionModeSaves.Current.SaveAbyss(data))
            {
                owned.Clear();
                owned.AddRange(before);
                SetStatLevel(rd, statKind, level);
                InGameText.Instance?.ShowText("无法保存强化，请重试", 2f, -400f);
                GameAPP.PlaySound(26, 0.5f, 1.0f);
                return;
            }
            GameAPP.PlaySound(30, 0.6f, 1.0f);
            LoadInventory();
        }

        private static void SetStatLevel(ReinforceData data, int statKind, int level)
        {
            if (statKind == 0) data.healthLevel = level;
            else if (statKind == 1) data.speedLevel = level;
            else data.damageLevel = level;
        }

        public void OnCardClicked(TheCard card)
        {
            if (card == null) return;
            if (removeMode) RemoveCard(card);
            else if (ReinforceMode) UpdateReinforceText(card.thePlantType);
        }

        public void RemoveCard(TheCard card)
        {
            if (card != null && cards.Contains(card)) RemoveOwnedCard(card.thePlantType);
        }

        private void RemoveOwnedCard(PlantType plant)
        {
            var data = AbyssManager.Data;
            var owned = data?.currentPlants;
            if (owned == null || owned.Count <= 1)
            {
                InGameText.Instance?.ShowText("至少保留1张植物卡牌", 2f, -400f);
                return;
            }
            int index = owned.IndexOf(plant);
            if (index < 0) return;
            owned.RemoveAt(index);
            if (!EvolutionModeSaves.Current.SaveAbyss(data))
            {
                owned.Insert(index, plant);
                InGameText.Instance?.ShowText("无法保存库存，请重试", 2f, -400f);
                return;
            }
            GameAPP.PlaySound(29, 0.5f, 1f);
            LoadInventory();
        }
    }
}
