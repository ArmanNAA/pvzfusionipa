using System;
using TMPro;
using UnityEngine;

namespace GodFruitNinja
{
    public sealed class FruitNinjaFeedback : MonoBehaviour
    {
        private sealed class Popup
        {
            public TextMeshPro Text;
            public Vector3 Origin;
            public float Age;
            public int Gesture;
            public bool Active;
        }

        private GodFruitNinjaController owner;
        private FruitNinjaAudio audioPool;
        private readonly FruitSwipeScore score = new FruitSwipeScore();
        private readonly Popup[] popups = new Popup[8];
        private bool wasRunning = true;
        private int nextPopup;

        public bool EnhancedFeedback { get; set; } = true;
        public FruitSwipeScore ManualSwipe => score;
        public event Action<int> ManualSliced;

        public void Initialize(GodFruitNinjaController controller)
        {
            owner = controller;
            audioPool = gameObject.GetComponent<FruitNinjaAudio>();
            if (audioPool == null) audioPool = gameObject.AddComponent<FruitNinjaAudio>();
            audioPool.Initialize();
            FruitNinjaBurst.Prewarm(transform, controller != null ? controller.SlashMaterial : null);
        }

        public void Begin()
        {
            GameObject outlinePrefab = Resources.Load<GameObject>("fonts/OutLinePrefab");
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("fonts/fzjz Dynamic");
            if (font == null && InGameUI.Instance != null)
                font = InGameUI.Instance.LevelName1 != null ? InGameUI.Instance.LevelName1.font : (InGameUI.Instance.sun != null ? InGameUI.Instance.sun.font : null);

            for (int i = 0; i < popups.Length; i++)
            {
                if (popups[i] != null && popups[i].Text != null) continue;
                GameObject go = outlinePrefab != null ? Instantiate(outlinePrefab, transform, false) : new GameObject("切瓜奖励" + i);
                if (outlinePrefab != null)
                {
                    go.transform.SetParent(transform, false);
                    go.name = "切瓜奖励" + i;
                }
                TextMeshPro tmp = go.GetComponent<TextMeshPro>();
                if (tmp == null) tmp = go.AddComponent<TextMeshPro>();
                if (font != null) tmp.font = font;
                tmp.fontSize = 5.5f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.sortingLayerID = SortingLayer.NameToID("up1");
                tmp.sortingOrder = 50;
                tmp.rectTransform.sizeDelta = new Vector2(8f, 1.65f);
                go.SetActive(false);

                popups[i] = new Popup { Text = tmp };
            }
        }

        public void BeginSlice(FruitSliceFeedback feedback, Sprite[] splats)
        {
            int manualCount = score.Register(feedback);
            if (EnhancedFeedback)
            {
                audioPool?.SetPaused(false);
                audioPool?.Slice(feedback, manualCount);
            }
            else
            {
                GameAPP.PlaySound(SoundType.Splat, 0.72f);
            }

            Material mat = owner != null ? owner.SlashMaterial : null;
            FruitNinjaBurst.Emit(transform, mat, splats, feedback, EnhancedFeedback ? 10 : 6, EnhancedFeedback);

            if (manualCount > 0)
                ManualSliced?.Invoke(manualCount);
        }

        public void CompleteSlice(FruitSliceFeedback feedback, SliceImpact impact)
        {
            score.AddImpact(feedback, impact);
            if (!EnhancedFeedback || feedback.Source != SliceSource.Manual) return;
            var (count, totalImpact) = score.GetTotals(feedback.GestureId);
            bool milestone = FruitSwipeScore.IsMilestone(count);
            if (!milestone && impact.Damage <= 0) return;

            Popup target = null;
            for (int i = 0; i < popups.Length; i++)
            {
                if (popups[i] != null && popups[i].Active && popups[i].Gesture == feedback.GestureId)
                {
                    target = popups[i];
                    break;
                }
            }
            if (target == null)
            {
                target = popups[nextPopup % popups.Length];
                nextPopup++;
            }
            if (target == null || target.Text == null) return;

            target.Gesture = feedback.GestureId;
            target.Origin = new Vector3(feedback.Position.x, feedback.Position.y + 0.55f, 0f);
            target.Age = 0f;
            target.Active = true;
            target.Text.gameObject.SetActive(true);
            if (milestone)
                target.Text.text = $"{count}连切  {DamageText(totalImpact.Damage)}";
            else
                target.Text.text = DamageText(impact.Damage);
            target.Text.color = feedback.Color;
            Animate(target);
        }

        private static string DamageText(long damage)
        {
            if (damage >= 100000000L) return (damage / 100000000.0).ToString("0.#") + "亿";
            if (damage >= 10000L) return (damage / 10000.0).ToString("0.#") + "万";
            return damage.ToString();
        }

        public void Clear()
        {
            score.Suspend();
            audioPool?.SetPaused(true);
            for (int i = 0; i < popups.Length; i++)
            {
                if (popups[i] == null) continue;
                popups[i].Active = false;
                if (popups[i].Text != null)
                    popups[i].Text.gameObject.SetActive(false);
            }
            FruitNinjaBurstPool pool = GetComponent<FruitNinjaBurstPool>();
            pool?.Clear();
        }

        private void Update()
        {
            bool running = owner == null || owner.FeedbackRunning;
            if (running != wasRunning)
            {
                wasRunning = running;
                audioPool?.SetPaused(!running);
            }
            if (!running) return;

            float dt = Time.deltaTime;
            for (int i = 0; i < popups.Length; i++)
            {
                Popup p = popups[i];
                if (p == null || !p.Active) continue;
                p.Age += dt;
                if (p.Age >= 0.85f)
                {
                    p.Active = false;
                    if (p.Text != null) p.Text.gameObject.SetActive(false);
                    continue;
                }
                Animate(p);
            }
        }

        private static void Animate(Popup popup)
        {
            if (popup.Text == null) return;
            float t = Mathf.Clamp01(popup.Age / 0.85f);
            popup.Text.transform.position = popup.Origin + new Vector3(0f, t * 0.75f, 0f);
            float scale = t < 0.2f ? Mathf.Lerp(0.75f, 1.15f, t / 0.2f) : Mathf.Lerp(1.15f, 0.95f, (t - 0.2f) / 0.8f);
            popup.Text.transform.localScale = Vector3.one * scale;
            Color c = popup.Text.color;
            c.a = 1f - Mathf.Pow(t, 1.8f);
            popup.Text.color = c;
        }
    }
}
