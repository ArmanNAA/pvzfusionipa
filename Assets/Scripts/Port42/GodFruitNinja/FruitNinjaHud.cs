using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GodFruitNinja
{
    public sealed class FruitNinjaHud : MonoBehaviour
    {
        private GodFruitNinjaController owner;
        private TextMeshProUGUI text;
        private TextMeshProUGUI combo;
        private TextMeshProUGUI remaining;
        private TextMeshProUGUI tactics;
        private RectTransform meter;
        private RectTransform meterBackground;
        private Button orbitalButton;
        private TextMeshProUGUI orbitalLabel;
        private Button consoleButton;
        private FruitBladeController manualBlade;
        private Button swingButton;
        private TextMeshProUGUI swingLabel;
        private float refreshTimer;
        private float pulse;

        private GameObject hudRoot;
        private bool eventsBound;

        public void Initialize(GodFruitNinjaController controller)
        {
            owner = controller;
            if (owner != null)
            {
                foreach (var blade in owner.GetComponentsInChildren<FruitBladeController>())
                {
                    if (blade.Automatic) continue;
                    manualBlade = blade;
                    break;
                }
            }
            BindOwnerEvents();
            EnsureUiMounted();
            Refresh();
            RefreshCombo();
            RefreshSwingButton();
        }

        private void BindOwnerEvents()
        {
            if (eventsBound || owner == null) return;
            eventsBound = true;
            owner.SliceResolved += OnSliceResolved;
            owner.FruitMissed += OnMiss;
            if (owner.Feedback != null)
                owner.Feedback.ManualSliced += OnManualSlice;
        }

        private void EnsureUiMounted()
        {
            InGameUI ui = InGameUI.Instance;
            Transform host = ui != null ? ui.transform : (InGameUIMgr.Instance != null ? InGameUIMgr.Instance.transform : null);
            if (host == null) return;

            if (hudRoot != null)
            {
                if (hudRoot.transform.parent != host)
                {
                    hudRoot.transform.SetParent(host, false);
                    if (hudRoot.TryGetComponent<RectTransform>(out var rt))
                    {
                        rt.anchorMin = Vector2.zero;
                        rt.anchorMax = Vector2.one;
                        rt.offsetMin = Vector2.zero;
                        rt.offsetMax = Vector2.zero;
                        rt.localScale = Vector3.one;
                    }
                }
                return;
            }

            var rootGo = new GameObject("FruitNinjaHudRoot", typeof(RectTransform));
            rootGo.layer = host.gameObject.layer;
            rootGo.transform.SetParent(host, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            hudRoot = rootGo;
            Transform parent = hudRoot.transform;

            TextMeshProUGUI sample = ui != null
                ? (ui.LevelName1 ?? ui.sun)
                : InGameUIMgr.Instance?.GetComponentInChildren<TextMeshProUGUI>(true);

            text = MakeText(sample, parent, "诸神水果忍者状态", 23f, new Vector2(26f, -18f), new Vector2(880f, 100f));
            combo = MakeText(sample, parent, "切瓜连击", 28f, new Vector2(26f, -65f), new Vector2(800f, 42f));
            remaining = MakeText(sample, parent, "连击剩余时间", 15f, new Vector2(303f, -46f), new Vector2(200f, 24f));
            tactics = MakeText(sample, parent, "水果战术状态", 18f, new Vector2(26f, -96f), new Vector2(1250f, 40f));

            meterBackground = MakeMeter("连击时间底条", new Color(1f, 1f, 1f, 0.14f), parent);
            meter = MakeMeter("连击剩余时间条", new Color(0.4f, 0.9f, 1f, 1f), parent);

            CreateTouchButtons(parent, sample);
        }

        private TextMeshProUGUI MakeText(TextMeshProUGUI sample, Transform parent, string goName, float size, Vector2 pos, Vector2 sizeDelta)
        {
            TextMeshProUGUI t;
            if (sample != null)
            {
                t = Instantiate(sample, parent, false);
            }
            else
            {
                var go = new GameObject(goName);
                go.transform.SetParent(parent, false);
                t = go.AddComponent<TextMeshProUGUI>();
            }
            t.name = goName;
            t.gameObject.SetActive(true);
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.color = Color.white;
            t.raycastTarget = false;
            RectTransform rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            return t;
        }

        private RectTransform MakeMeter(string goName, Color tint, Transform parent)
        {
            var go = new GameObject(goName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = tint;
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(28f, -51f);
            rt.sizeDelta = new Vector2(260f, 4f);
            return rt;
        }

        private void CreateTouchButtons(Transform parent, TextMeshProUGUI sample)
        {
            TMP_FontAsset font = sample != null ? sample.font : Resources.Load<TMP_FontAsset>("fonts/fzjz Dynamic");

            // Orbital strike trigger button for iPad touch (also works on desktop click)
            var orbGo = new GameObject("轨道炮触摸按钮", typeof(RectTransform), typeof(Image), typeof(Button));
            orbGo.transform.SetParent(parent, false);
            var orbImg = orbGo.GetComponent<Image>();
            orbImg.color = new Color(0.18f, 0.34f, 0.52f, 0.88f);
            RectTransform orbRt = orbGo.GetComponent<RectTransform>();
            orbRt.anchorMin = new Vector2(1f, 0f);
            orbRt.anchorMax = new Vector2(1f, 0f);
            orbRt.pivot = new Vector2(1f, 0f);
            orbRt.anchoredPosition = new Vector2(-24f, 24f);
            orbRt.sizeDelta = new Vector2(190f, 56f);

            orbitalButton = orbGo.GetComponent<Button>();
            orbitalButton.onClick.AddListener(() =>
            {
                if (owner != null) owner.TryLaunchOrbitalStrike();
                Refresh();
            });

            var orbTextGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            orbTextGo.transform.SetParent(orbGo.transform, false);
            orbitalLabel = orbTextGo.GetComponent<TextMeshProUGUI>();
            if (font != null) orbitalLabel.font = font;
            orbitalLabel.fontSize = 20f;
            orbitalLabel.alignment = TextAlignmentOptions.Center;
            orbitalLabel.color = Color.white;
            orbitalLabel.text = "轨道炮就绪";
            RectTransform orbLblRt = orbitalLabel.rectTransform;
            orbLblRt.anchorMin = Vector2.zero;
            orbLblRt.anchorMax = Vector2.one;
            orbLblRt.offsetMin = Vector2.zero;
            orbLblRt.offsetMax = Vector2.zero;
            orbGo.SetActive(false);

            // Console toggle pill button
            var conGo = new GameObject("词条控制台按钮", typeof(RectTransform), typeof(Image), typeof(Button));
            conGo.transform.SetParent(parent, false);
            var conImg = conGo.GetComponent<Image>();
            conImg.color = new Color(0.12f, 0.16f, 0.24f, 0.82f);
            RectTransform conRt = conGo.GetComponent<RectTransform>();
            conRt.anchorMin = new Vector2(1f, 1f);
            conRt.anchorMax = new Vector2(1f, 1f);
            conRt.pivot = new Vector2(1f, 1f);
            conRt.anchoredPosition = new Vector2(-300f, -18f);
            conRt.sizeDelta = new Vector2(140f, 40f);

            consoleButton = conGo.GetComponent<Button>();
            consoleButton.onClick.AddListener(() =>
            {
                if (owner != null) owner.ToggleConsole();
            });

            var conTextGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            conTextGo.transform.SetParent(conGo.transform, false);
            var conTxt = conTextGo.GetComponent<TextMeshProUGUI>();
            if (font != null) conTxt.font = font;
            conTxt.fontSize = 18f;
            conTxt.alignment = TextAlignmentOptions.Center;
            conTxt.color = Color.white;
            conTxt.text = "词条控制台";
            RectTransform conLblRt = conTxt.rectTransform;
            conLblRt.anchorMin = Vector2.zero;
            conLblRt.anchorMax = Vector2.one;
            conLblRt.offsetMin = Vector2.zero;
            conLblRt.offsetMax = Vector2.zero;
            conGo.SetActive(false);

            var swingGo = new GameObject("自动挥刀", typeof(RectTransform), typeof(Image), typeof(Button));
            swingGo.transform.SetParent(parent, false);
            var swingRt = (RectTransform)swingGo.transform;
            swingRt.anchorMin = swingRt.anchorMax = swingRt.pivot = new Vector2(1f, 0f);
            swingRt.anchoredPosition = new Vector2(-24f, 104f);
            swingRt.sizeDelta = new Vector2(150f, 52f);
            swingButton = swingGo.GetComponent<Button>();
            swingButton.targetGraphic = swingGo.GetComponent<Image>();
            swingButton.targetGraphic.color = new Color(0.12f, 0.16f, 0.24f, 0.82f);
            swingButton.onClick.AddListener(() =>
            {
                if (manualBlade != null) manualBlade.ToggleContinuousSwing();
                RefreshSwingButton();
            });
            swingLabel = MakeText(sample, swingRt, "Label", 18f, Vector2.zero, Vector2.zero);
            if (font != null) swingLabel.font = font;
            swingLabel.alignment = TextAlignmentOptions.Center;
            swingLabel.rectTransform.anchorMin = Vector2.zero;
            swingLabel.rectTransform.anchorMax = Vector2.one;
            swingLabel.rectTransform.offsetMin = swingLabel.rectTransform.offsetMax = Vector2.zero;
            swingGo.SetActive(false);
        }

        private void OnManualSlice(int count) => RefreshCombo();
        private void OnSliceResolved(FruitSliceFeedback feedback, SliceImpact impact) => RefreshCombo();

        private void OnMiss()
        {
            if (owner != null)
            {
                Refresh();
                RefreshCombo();
            }
            if (meter != null) meter.sizeDelta = new Vector2(0f, 4f);
            if (remaining != null) remaining.SetText("0.0秒");
        }

        private void RefreshCombo()
        {
            if (combo == null || owner == null || owner.Rules == null) return;
            combo.SetText("连击 {0}  /  伤害 ×{1:0.0}  /  Miss：{2}",
                owner.Rules.ComboCount,
                owner.Rules.ComboDamage,
                owner.Rules.MissCount);
            pulse = 1f;
        }

        private void Update()
        {
            if (owner == null || owner.Rules == null) return;
            if (hudRoot == null) EnsureUiMounted();
            if (hudRoot != null)
            {
                bool active = owner.ProgressSelected && !owner.ControlsBlocked && !TouchSkillRouter.ModalOpen
                    && GameAPP.theGameStatus == 0 && Time.timeScale > 0f;
                if (hudRoot.activeSelf != active) hudRoot.SetActive(active);
                RefreshSwingButton();
                if (!active) return;
            }

            float progress = owner.ComboProgress;
            if (meter != null)
                meter.sizeDelta = new Vector2(260f * progress, 4f);
            if (remaining != null)
                remaining.SetText("{0:0.0}秒", progress * owner.Rules.ComboWindow);

            if (pulse > 0f && combo != null)
            {
                pulse = Mathf.Max(0f, pulse - Time.unscaledDeltaTime * 7f);
                float scale = 1f + Mathf.Sin(pulse * Mathf.PI) * 0.12f;
                combo.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.2f;
                Refresh();
                RefreshCombo();
            }
        }

        private void RefreshSwingButton()
        {
            if (swingButton == null) return;
            bool show = manualBlade != null && owner != null && owner.Running && !TouchSkillRouter.ModalOpen;
            if (swingButton.gameObject.activeSelf != show)
            {
                swingButton.gameObject.SetActive(show);
                if (show) UISafeAreaAdapter.EnsureTouchTarget(swingButton.targetGraphic);
            }
            if (!show) return;
            string label = manualBlade.ContinuousSwing ? "自动挥刀：开" : "自动挥刀：关";
            if (swingLabel.text != label) swingLabel.text = label;
        }

        private void Refresh()
        {
            if (owner == null || owner.Rules == null) return;
            FruitNinjaRules r = owner.Rules;

            if (text != null)
            {
                int normalDmg = r.Damage(MelonKind.Normal, 1f);
                text.SetText(
                    "第{0}/{1}轮  /  基础伤害 {2}  /  每次{3}瓜  /  间隔 {4:0.00}s  /  幸运 +{5:0.0}",
                    owner.Round,
                    owner.TotalRounds,
                    normalDmg,
                    r.TotalVolleyCount,
                    r.LaunchInterval,
                    r.Lucky);
            }

            if (tactics != null)
            {
                var sb = new StringBuilder();
                if (r.Has(FruitUpgrade.NutGuard))
                    sb.Append($"坚果护体({owner.LivingGuards}/5)  ");
                if (r.Has(FruitUpgrade.PrecisionStrike))
                    sb.Append($"精准打击({owner.PrecisionShotsFired})  ");
                if (r.Has(FruitUpgrade.OrbitalStrike))
                {
                    float rem = owner.OrbitalRemaining;
                    sb.Append(owner.OrbitalInFlight
                        ? "轨道炮(下落中)  "
                        : (rem <= 0f ? "[1/按钮]轨道炮就绪  " : $"轨道炮({rem:0.0}s)  "));
                }
                if (r.AutoBladeCount > 0)
                    sb.Append($"自动刀×{r.AutoBladeCount}  ");
                tactics.SetText(sb.Length > 0 ? sb.ToString() : "滑动切西瓜攻击僵尸");
            }

            if (orbitalButton != null)
            {
                bool showOrb = r.Has(FruitUpgrade.OrbitalStrike) && owner.Running;
                if (orbitalButton.gameObject.activeSelf != showOrb)
                    orbitalButton.gameObject.SetActive(showOrb);
                if (showOrb && orbitalLabel != null)
                {
                    float rem = owner.OrbitalRemaining;
                    orbitalButton.interactable = rem <= 0f && !owner.OrbitalInFlight && !owner.ControlsBlocked;
                    orbitalLabel.text = owner.OrbitalInFlight
                        ? "轨道炮打击中"
                        : (rem <= 0f ? "发射轨道炮" : $"冷却 {rem:0}s");
                }
            }

            if (consoleButton != null)
            {
                bool showDebug = GameAPP.developerMode && owner.DebugReady;
                if (consoleButton.gameObject.activeSelf != showDebug)
                    consoleButton.gameObject.SetActive(showDebug);
            }
        }

        private void OnDestroy()
        {
            if (hudRoot != null) Destroy(hudRoot);
            if (owner != null)
            {
                owner.SliceResolved -= OnSliceResolved;
                owner.FruitMissed -= OnMiss;
                if (owner.Feedback != null)
                    owner.Feedback.ManualSliced -= OnManualSlice;
            }
        }
    }
}
