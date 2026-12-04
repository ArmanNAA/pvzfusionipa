using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NewPVZ.GameLevel;

namespace NewPVZ.Game.BoardInput
{
    internal sealed class FusionPlacementHints : MonoBehaviour
    {
        private readonly List<(RectTransform rect, Image plant)> badges = new List<(RectTransform, Image)>();
        private RectTransform root;
        private Sprite background;
        private Texture2D backgroundTexture;

        internal void Refresh(Card card, Camera uiCamera, Camera worldCamera)
        {
            if (card == null || card.zombieCard || card.board == null || card.board.grids == null || GridManager.Instance == null || EntityManager.Instance == null)
            {
                Hide();
                return;
            }

            root = transform as RectTransform;
            if (root == null) return;
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            Camera wCam = worldCamera != null ? worldCamera : Camera.main;
            int badgeIndex = 0;
            int cols = card.board.ColumNum;
            int rows = card.board.RowNum;

            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    if (!card.board.TryGetGrid(c, r, out Grid grid) || grid == null || grid.plants == null || grid.plants.Count == 0)
                        continue;

                    for (int p = 0; p < grid.plants.Count; p++)
                    {
                        PlantEntity existing = grid.plants[p];
                        if (existing == null || existing.IsDead) continue;
                        if (!EntityManager.Instance.TryGetFusionResult(card.thePlantType, existing.thePlantType, out PlantType result))
                            continue;
                        if (!grid.TryResolvePlantPlacement(card.thePlantType, out PlantType resolved, out PlantEntity replaced, null) ||
                            replaced != existing || resolved != result)
                            continue;
                        if (LevelManager.Instance?.Progress != null && !LevelManager.Instance.Progress.IsRecipeUnlocked(result))
                            continue;
                        if (!EntityManager.Instance.plantPreviews.TryGetValue(result, out Sprite icon) || icon == null)
                            continue;
                        if (wCam == null) continue;

                        Bounds bounds = GridManager.Instance.GetBoundsFromGrid(c, r);
                        Vector2 minScreen = wCam.WorldToScreenPoint(bounds.min);
                        Vector2 maxScreen = wCam.WorldToScreenPoint(bounds.max);
                        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, minScreen, uiCamera, out Vector2 minLocal) ||
                            !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, maxScreen, uiCamera, out Vector2 maxLocal))
                            continue;

                        float badgeSize = Mathf.Clamp(Mathf.Min(Mathf.Abs(maxLocal.x - minLocal.x), Mathf.Abs(maxLocal.y - minLocal.y)) * 0.42f, 24f, 64f);
                        var badge = GetBadge(badgeIndex++);
                        badge.rect.gameObject.SetActive(true);
                        badge.rect.sizeDelta = new Vector2(badgeSize, badgeSize);
                        badge.rect.anchoredPosition = new Vector2(maxLocal.x - badgeSize * 0.5f, maxLocal.y - badgeSize * 0.5f);
                        badge.plant.sprite = icon;
                        break;
                    }
                }
            }

            for (int i = badgeIndex; i < badges.Count; i++)
            {
                if (badges[i].rect != null)
                    badges[i].rect.gameObject.SetActive(false);
            }
        }

        private (RectTransform rect, Image plant) GetBadge(int index)
        {
            while (badges.Count <= index)
            {
                if (background == null) CreateBackground();
                Image bg = CreateImage("FusionBadge", root);
                bg.sprite = background;
                RectTransform bgRect = bg.rectTransform;
                bgRect.anchorMin = new Vector2(0.5f, 0.5f);
                bgRect.anchorMax = new Vector2(0.5f, 0.5f);
                bgRect.pivot = new Vector2(0.5f, 0.5f);

                Image icon = CreateImage("Plant", bgRect);
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = Vector2.zero;
                icon.rectTransform.anchorMax = Vector2.one;
                icon.rectTransform.offsetMin = new Vector2(4f, 4f);
                icon.rectTransform.offsetMax = new Vector2(-4f, -4f);

                badges.Add((bgRect, icon));
            }
            return badges[index];
        }

        private Image CreateImage(string name, RectTransform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent != null ? parent.gameObject.layer : 5;
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private void CreateBackground()
        {
            backgroundTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            backgroundTexture.wrapMode = TextureWrapMode.Clamp;
            Color32 fill = new Color32(255, 240, 170, 210);
            backgroundTexture.SetPixels32(new[] { fill, fill, fill, fill });
            backgroundTexture.Apply(false, false);
            background = Sprite.Create(backgroundTexture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
        }

        internal void Hide()
        {
            if (gameObject != null && gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (background != null) Destroy(background);
            if (backgroundTexture != null) Destroy(backgroundTexture);
        }
    }
}
