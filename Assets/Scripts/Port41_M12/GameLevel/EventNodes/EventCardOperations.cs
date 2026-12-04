using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

namespace GameLevel.EventNodes
{
    public static class EventCardOperations
    {
        internal const int MaximumZombieCardValue = 1000000;

        public static CardSlotManager ActiveManager()
        {
            var plantHud = ActiveHud(InGameUI.Instance);
            if (plantHud != null) return plantHud.CardSlotManager;
            return ActiveHud(InGameUI_IZ.Instance)?.CardSlotManager;
        }

        public static bool Delete(CardUI card)
        {
            if (card == null) return false;
            var cardObject = card.gameObject;
            var mouse = Mouse.Instance;
            if (mouse != null && (mouse.theItemOnMouse == cardObject || mouse.theCardOnMouse == card))
            {
                mouse.ClearItemOnMouse(true);
                CursorChange.SetDefaultCursor();
            }
            var hud = card.GetComponentInParent<InGameUIMgr>();
            var iz = card.GetComponentInParent<InGameUI_IZ>();
            var plantHud = card.GetComponentInParent<InGameUI>();
            (iz != null ? iz.CardSlotManager : plantHud != null ? plantHud.CardSlotManager : ActiveManager())
                ?.DeleteCard(card);
            if (hud != null && hud.cardOnBank != null && Array.IndexOf(hud.cardOnBank, cardObject) >= 0)
            {
                bool destroysCard = card.IsEvolutionCard || card.parent == null;
                hud.RemoveCardFromBank(cardObject);
                if (destroysCard) return true;
            }
            else if (iz != null) iz.RemoveCardFromBank(card, quick: true);
            else if (plantHud != null) plantHud.RemoveCardFromBank(card, quick: true);
            cardObject.SetActive(false);
            UnityEngine.Object.Destroy(cardObject);
            return true;
        }
        public static int DeletePlantCards(PlantType type)
        {
            int removed = 0;
            foreach (var c in GetCards())
            {
                if (c != null && c.thePlantType == type && Delete(c))
                    removed++;
            }
            return removed;
        }
        public static List<CardUI> GetCards()
        {
            var result = new List<CardUI>();
            var seen = new HashSet<CardUI>();
            void Add(CardUI c)
            {
                if (c != null && seen.Add(c)) result.Add(c);
            }
            var plantHud = ActiveHud(InGameUI.Instance);
            if (plantHud != null)
            {
                foreach (var c in plantHud.Cards) Add(c);
                foreach (var c in plantHud.GetComponentsInChildren<CardUI>(true)) Add(c);
            }
            var iz = ActiveHud(InGameUI_IZ.Instance);
            if (iz != null)
            {
                foreach (var c in iz.Cards) Add(c);
                foreach (var c in iz.GetComponentsInChildren<CardUI>(true)) Add(c);
            }
            var hud = ActiveHud(InGameUIMgr.Instance);
            if (hud != null && hud.isActiveAndEnabled && hud.cardOnBank != null)
                foreach (var slot in hud.cardOnBank)
                    if (slot != null && slot.TryGetComponent<CardUI>(out var card)) Add(card);
            var mgr = ActiveManager();
            if (mgr?.cards != null) foreach (var c in mgr.cards) Add(c);
            return result;
        }

        internal static IZECard AddZombieCard(ZombieType type, int price, float cooldown, bool ready)
        {
            var board = Board.Instance;
            var hud = ActiveHud<InGameUI_IZ>(null);
            int id = (int)type;
            if (board == null || hud == null || hud.seed == null || id < 0 || GameAPP.zombiePrefab[id] == null
                || (GameAPP.theBoardLevel <= 12 && id >= 14 && id <= 20)
                || !TryGetZombieCardDefaults(type, out int defaultPrice, out float defaultCooldown))
                return null;

            var slot = Array.Find(hud.seed, IsFreeZombieSlot);
            var prefab = Resources.Load<GameObject>("items/ZombieCard");
            if (slot == null || prefab == null || !prefab.TryGetComponent<IZECard>(out var template)) return null;

            var card = UnityEngine.Object.Instantiate(template, slot.transform, false);
            card.theZombieType = id;
            card.theZombieCost = price < 0 ? defaultPrice : price;
            if (card.transform.Find("Icon")?.GetComponent<Image>() is Image icon)
            {
                icon.sprite = EvolutionZombieIndex.GetPortrait(id) ?? icon.sprite;
                icon.preserveAspect = true;
                icon.rectTransform.localScale = Vector3.one;
                icon.rectTransform.sizeDelta = new Vector2(88, 88);
            }
            InGameHudControls.Pin(card.gameObject, slot.transform, new Vector2(.5f, .5f), Vector2.zero, .45f);
            InGameHudControls.UseRootGraphic(card.gameObject);
            hud.zombieCards ??= new List<IZECard>();
            hud.zombieCards.Add(card);

            float duration = cooldown < 0f ? defaultCooldown : cooldown;
            SetZombieCardCooldown(card, duration, ready ? 0f : duration);
            return card;
        }

        internal static int DeleteZombieCards(ZombieType type)
        {
            var hud = ActiveHud<InGameUI_IZ>(null);
            var board = Board.Instance;
            var mouse = board != null ? board.GetComponent<Mouse>() : null;
            int count = 0;
            foreach (var card in GetZombieCards(hud, type))
            {
                if (mouse != null && mouse.theIZECardOnMouse == card)
                {
                    mouse.ClearItemOnMouse(true);
                    CursorChange.SetDefaultCursor();
                }
                hud.zombieCards?.Remove(card);
                card.transform.SetParent(null, false);
                card.Die();
                count++;
            }
            return count;
        }

        internal static IEnumerable<IZECard> GetZombieCards(ZombieType type) =>
            GetZombieCards(ActiveHud<InGameUI_IZ>(null), type);

        internal static void SetZombieCardCooldown(IZECard card, float duration, float remaining)
        {
            if (!card.TryGetComponent<ZombieCardCooldown>(out var cooldown))
                cooldown = card.gameObject.AddComponent<ZombieCardCooldown>();
            cooldown.Configure(card, Board.Instance, duration, remaining);
        }

        internal static bool TryGetZombieCardCooldown(ZombieType type, out float duration, out float remaining)
        {
            duration = remaining = 0f;
            foreach (var card in GetZombieCards(type))
            {
                if (card.TryGetComponent<ZombieCardCooldown>(out var cooldown))
                {
                    duration = cooldown.Duration;
                    remaining = cooldown.Remaining;
                }
                // Authored bank cards start with no cooldown until an event configures them.
                return true;
            }
            return false;
        }

        private static T ActiveHud<T>(T fallback) where T : Behaviour
        {
            var board = Board.Instance;
            var root = board != null ? board.theInGameUI : null;
            var hud = board == null ? fallback : root != null ? root.GetComponent<T>() : null;
            return hud != null && hud.gameObject.activeInHierarchy ? hud : null;
        }

        private static IEnumerable<IZECard> GetZombieCards(InGameUI_IZ hud, ZombieType type)
        {
            if (hud == null || hud.seed == null) yield break;
            var seen = new HashSet<IZECard>();
            foreach (var slot in hud.seed)
            {
                if (slot == null) continue;
                foreach (var card in slot.GetComponentsInChildren<IZECard>(true))
                {
                    if (card != null && card.gameObject.activeSelf && !card.isMindControlled
                        && card.theZombieType == (int)type && seen.Add(card))
                        yield return card;
                }
            }
        }

        private static bool IsFreeZombieSlot(GameObject slot) => slot != null
            && slot.GetComponentInChildren<IZECard>(true) == null
            && Array.TrueForAll(slot.GetComponentsInChildren<CardUI>(true), card => !card.gameObject.activeSelf);

        private static bool TryGetZombieCardDefaults(ZombieType type, out int price, out float cooldown)
        {
            var custom = Board.Instance != null && LevelManager.TryGetLevelData(out var active) && active is CustomLevelData level
                ? level.SerializedLevelData?.zombieStatOverrides?.Find(entry => entry != null && entry.theZombieType == type)
                : null;
            if (custom != null)
            {
                price = custom.cost;
                cooldown = custom.cd;
                return true;
            }
            if (TypeConfiguration.TryGetZombieAsset((int)type, out var asset) && asset != null && asset.HasStats && asset.Data != null)
            {
                price = asset.Data.cost;
                cooldown = asset.Data.cd;
                return true;
            }
            var data = ZombieDataManager.GetZombieData(type);
            price = data?.cost ?? 0;
            cooldown = data?.cd ?? 0f;
            return data != null;
        }
    }

    internal sealed class ZombieCardCooldown : MonoBehaviour
    {
        private IZECard card;
        private Board board;
        private Slider bar;

        internal float Duration { get; private set; }
        internal float Remaining { get; private set; }

        internal void Configure(IZECard owner, Board ownerBoard, float duration, float remaining)
        {
            if (card == null)
            {
                card = owner;
                bar = card.GetComponentInChildren<Slider>(true);
                card.onSetZombie += Restart;
            }
            board = ownerBoard;
            Duration = duration;
            Remaining = remaining;
            RefreshBar();
        }

        private void Update()
        {
            if (board == null || board != Board.Instance || board.over || Remaining <= 0f) return;
            if (board.freeCD) Remaining = 0f;
            else if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame)
                Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
            RefreshBar();
        }

        private void Restart(Zombie zombie)
        {
            if (board == null || zombie == null || zombie.board != board) return;
            Remaining = board.freeCD ? 0f : Duration;
            RefreshBar();
        }

        private void RefreshBar()
        {
            if (bar != null) bar.normalizedValue = Duration > 0f ? Remaining / Duration : 0f;
        }

        private void OnDestroy()
        {
            if (card != null) card.onSetZombie -= Restart;
        }
    }
}
