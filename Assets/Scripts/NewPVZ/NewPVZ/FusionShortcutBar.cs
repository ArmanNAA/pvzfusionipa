using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using NewPVZ.Game.BoardInput;
using NewPVZ.GameLevel;

namespace NewPVZ
{
    public sealed class FusionShortcutBar : MonoBehaviour
    {
        private static readonly Color heldColor = new Color(1f, 0.92f, 0.55f, 1f);
        private static readonly Predicate<FusionShortcut> canPick = s => s != null && s.CanPick();

        [SerializeField] private RectTransform panel;
        [SerializeField] private ScrollRect list;
        [Range(0.5f, 1f)]
        [SerializeField] private float cardScale = 0.8f;
        [Min(0f)]
        [SerializeField] private float spacing = 8f;

        private readonly List<(Card view, List<FusionShortcut> routes)> entries = new List<(Card, List<FusionShortcut>)>();
        private InGameUI owner;
        private float preferredHeight;

        internal void Bind(InGameUI hud)
        {
            owner = hud;
            if (owner == null || owner.cardPrefab == null || owner.seedBankCards == null || list == null || list.content == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].view != null)
                    Destroy(entries[i].view.gameObject);
            }
            entries.Clear();

            List<Card> deckCards = owner.seedBankCards
                .SelectMany(s => s.cards)
                .Where(c => c != null && !c.zombieCard)
                .ToList();
            if (deckCards.Count == 0) return;

            var cardsByPlant = deckCards.ToLookup(c => c.thePlantType);
            DaytimeProgress progress = LevelManager.Instance?.Progress;
            if (progress == null) return;

            var byResult = new Dictionary<PlantType, List<FusionShortcut>>();
            foreach (var recipe in progress.GetUnlockedRecipes())
            {
                if (EntityManager.Instance == null || !EntityManager.Instance.HasPlantDefinition(recipe.result))
                    continue;

                var firstCards = cardsByPlant[recipe.incoming].ToList();
                var secondCards = cardsByPlant[recipe.existing].ToList();
                if (firstCards.Count == 0 || secondCards.Count == 0)
                    continue;

                Card first = firstCards[0];
                Card second = secondCards.FirstOrDefault(c => c != first);
                if (second == null)
                    continue;

                if (!byResult.TryGetValue(recipe.result, out var routes))
                {
                    routes = new List<FusionShortcut>();
                    byResult[recipe.result] = routes;
                }
                routes.Add(new FusionShortcut(first, second, recipe.result));
            }

            Rect cardRect = ((RectTransform)owner.cardPrefab.transform).rect;
            Vector2 cardSize = cardRect.size;
            float itemHeight = cardRect.height * cardScale;

            foreach (var kv in byResult)
            {
                kv.Value.Sort((a, b) => a.Cost.CompareTo(b.Cost));
                AddEntry(kv.Value, cardSize, itemHeight);
            }
            float contentHeight = entries.Count > 0 ? entries.Count * (itemHeight + spacing) - spacing : 0f;
            list.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
            preferredHeight = Mathf.Min(Mathf.Max(itemHeight + 16f, contentHeight + 16f), 600f);
            Resize();
        }

        private void AddEntry(List<FusionShortcut> routes, Vector2 cardSize, float itemHeight)
        {
            if (routes == null || routes.Count == 0 || owner?.cardPrefab == null || list?.content == null)
                return;

            PlantType result = routes[0].Result;
            Card view = Instantiate(owner.cardPrefab, list.content, false);
            view.name = string.Format("Shortcut_{0}", result);
            view.thePlantType = result;
            view.zombieCard = false;
            view.inGameUI = owner;
            view.board = owner.board;
            view.enabled = false;

            if (view.transform is RectTransform rt)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.sizeDelta = cardSize;
                rt.localScale = Vector3.one * cardScale;
                rt.anchoredPosition = new Vector2(0f, -(entries.Count * (itemHeight + spacing) + itemHeight * 0.5f));
            }

            view.RefreshIcon();
            if (view.costText != null) view.costText.text = routes[0].Cost.ToString();
            if (view.cdMask != null) view.cdMask.fillAmount = 0f;

            FusionShortcutCard sc = view.gameObject.AddComponent<FusionShortcutCard>();
            sc.Pick = (pointerId, pos) => Pick(routes, pointerId, pos);
            entries.Add((view, routes));
        }

        private void Pick(List<FusionShortcut> routes, int pointerId, Vector2 pointerPos)
        {
            Board board = owner != null ? owner.board : Board.Instance;
            if (board?.boardInput == null) return;

            if (board.boardInput.inputItem is Input_FusionShortcut ifs && routes.Contains(ifs.Shortcut))
            {
                board.boardInput.ChangeInputType(InputType.None);
                GameAPP.audioManager?.PlaySound(SoundType.Tap2, 0.5f);
                return;
            }

            FusionShortcut chosen = routes.Find(canPick);
            if (chosen != null && board.boardInput.ChangeInputType(InputType.FusionShortcut, chosen) && pointerId >= 0)
                board.boardInput.ArmTouchDrag(pointerId, pointerPos);
        }

        internal void Refresh(bool show)
        {
            bool visible = show && entries.Count > 0;
            if (gameObject.activeSelf != visible)
                gameObject.SetActive(visible);
            if (!visible) return;

            Board board = owner != null ? owner.board : Board.Instance;
            FusionShortcut active = board?.boardInput?.inputItem is Input_FusionShortcut ifs ? ifs.Shortcut : null;

            for (int i = 0; i < entries.Count; i++)
            {
                var (view, routes) = entries[i];
                if (view == null) continue;
                FusionShortcut best = routes.Find(canPick) ?? routes[0];
                if (view.costText != null) view.costText.text = best.Cost.ToString();
                if (view.cdMask != null)
                {
                    float max = Mathf.Max(0.01f, best.MaxCooldown);
                    view.cdMask.fillAmount = best.MaxCooldown > 0f ? Mathf.Clamp01(best.Cooldown / max) : 0f;
                }
                if (view.interactMask != null)
                    view.interactMask.gameObject.SetActive(!best.CanPick());
                if (view.background != null)
                    view.background.color = active != null && routes.Contains(active) ? heldColor : Color.white;
            }
        }

        private void OnRectTransformDimensionsChange() => Resize();

        private void Resize()
        {
            if (panel != null && preferredHeight > 0f)
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, preferredHeight);
        }
    }
}
