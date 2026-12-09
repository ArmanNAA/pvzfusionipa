using System;
using System.Collections.Generic;
using NewPVZ.GameLevel;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewPVZ
{
    public sealed class MultipleChoiceMenu : BaseMenu
    {
        [SerializeField] private MultipleChoiceOption sampleOption;
        [SerializeField] private RectTransform content;
        [SerializeField] private TextMeshProUGUI heading;
        [SerializeField] private TheButton confirmButton;
        [SerializeField] private TextMeshProUGUI confirmText;

        private readonly List<MultipleChoiceOption> options = new List<MultipleChoiceOption>();
        private readonly HashSet<PlantType> selected = new HashSet<PlantType>();
        private DaytimeProgress progress;
        private DaytimeProgress.Reward reward;
        private Action onClaimed;
        private float designWidth;
        private bool claimed;

        public override void BindingButtons()
        {
            confirmButton?.onClick?.AddListener(Confirm);
        }

        internal void Show(DaytimeProgress progress, DaytimeProgress.Reward reward, Action onClaimed)
        {
            this.progress = progress;
            this.reward = reward;
            this.onClaimed = onClaimed;
            claimed = false;
            selected.Clear();

            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] != null)
                    Destroy(options[i].gameObject);
            }
            options.Clear();

            if (sampleOption != null)
                sampleOption.gameObject.SetActive(false);

            int pickCount = reward != null ? reward.PickCount : 1;
            int optionCount = reward != null && reward.Options != null ? reward.Options.Count : 0;

            if (heading != null)
                heading.text = string.Format("Choose {0} Plants to Unlock", pickCount);

            if (content != null)
            {
                HorizontalLayoutGroup layout = content.GetComponent<HorizontalLayoutGroup>();
                if (layout != null && sampleOption != null)
                {
                    RectTransform sampleRect = sampleOption.GetComponent<RectTransform>();
                    float itemWidth = sampleRect != null ? sampleRect.rect.width : 300f;
                    designWidth = Mathf.Max(0, optionCount - 1) * (itemWidth + layout.spacing) + itemWidth + 256f;
                }
                else
                {
                    designWidth = optionCount * 320f + 256f;
                }
            }
            UpdateLayout();

            if (reward?.Options != null && sampleOption != null && content != null)
            {
                foreach (PlantFusionRecipes.Recipe recipe in reward.Options)
                {
                    PlantFusionRecipes.Recipe r = recipe;
                    MultipleChoiceOption opt = Instantiate(sampleOption, content, false);
                    opt.gameObject.SetActive(true);
                    Sprite sprite = null;
                    EntityManager.Instance?.plantPreviews?.TryGetValue(r.result, out sprite);
                    string plantName = FusionRecipeDisplay.GetPlantName(r.result);
                    string matText = FusionRecipeDisplay.GetMaterials(r);
                    opt.Show(plantName, matText, sprite, () => Select(r.result, opt));
                    options.Add(opt);
                }
            }

            UpdateConfirm();
        }

        private void OnRectTransformDimensionsChange()
        {
            UpdateLayout();
        }

        private void UpdateLayout()
        {
            if (content == null || designWidth <= 0f) return;
            RectTransform parentRect = content.parent as RectTransform;
            if (parentRect == null) return;
            float available = parentRect.rect.width;
            if (available <= 0f) return;
            float scale = Mathf.Min(1f, (available - 48f) / designWidth);
            content.anchorMin = new Vector2(0.5f, 0.5f);
            content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.localScale = new Vector3(scale, scale, 1f);
            HorizontalLayoutGroup layout = content.GetComponent<HorizontalLayoutGroup>();
            if (layout != null)
            {
                layout.childAlignment = TextAnchor.MiddleCenter;
            }
        }

        private void Select(PlantType result, MultipleChoiceOption option)
        {
            if (GameAPP.UIManager == null || GameAPP.UIManager.Current != this) return;
            if (claimed || reward == null) return;

            if (reward.PickCount <= 1)
            {
                selected.Clear();
                for (int i = 0; i < options.Count; i++)
                {
                    if (options[i] != null)
                        options[i].SetSelected(options[i] == option);
                }
                selected.Add(result);
            }
            else if (selected.Contains(result))
            {
                selected.Remove(result);
                if (option != null) option.SetSelected(false);
            }
            else if (selected.Count < reward.PickCount)
            {
                selected.Add(result);
                if (option != null) option.SetSelected(true);
            }

            UpdateConfirm();
        }

        private void UpdateConfirm()
        {
            int need = reward != null ? reward.PickCount : 1;
            int cur = selected.Count;
            if (confirmText != null)
                confirmText.text = string.Format("Confirm {0}/{1}", cur, need);
            if (confirmButton != null)
                confirmButton.enabled = cur == need;
        }

        private void Confirm()
        {
            if (GameAPP.UIManager == null || GameAPP.UIManager.Current != this) return;
            if (claimed || reward == null || selected.Count != reward.PickCount) return;

            if (progress == null || !progress.ClaimReward(reward, selected))
            {
                GameAPP.audioManager?.PlaySound(SoundType.Buzzer, 0.5f);
                SecondCheckMenu.Show("存档未保存，请检查文件后重试", null);
                return;
            }

            claimed = true;
            GameAPP.audioManager?.PlaySound(SoundType.Tap, 0.5f);
            GameAPP.cursorManager?.SetCursor(CursorType.Default);
            gameObject.SetActive(false);
            Pop();
            onClaimed?.Invoke();
        }
    }
}
