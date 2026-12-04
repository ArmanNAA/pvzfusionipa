using System;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GodFruitNinja
{
    public sealed class FruitNinjaConsole : MonoBehaviour
    {
        private GodFruitNinjaController owner;
        private RectTransform root;
        private RectTransform content;
        private TMP_InputField search;
        private TMP_InputField command;
        private TextMeshProUGUI status;
        private TextMeshProUGUI result;
        private TextMeshProUGUI qualityLabel;
        private TMP_FontAsset font;
        private Quality quality = Quality.Default;
        private float resumeScale;
        private float refreshTime;
        private int resumeStatus;
        private int closedFrame = -1;

        public bool IsOpen => root != null && root.gameObject.activeSelf;
        public bool BlocksGameInput => IsOpen || closedFrame == Time.frameCount;

        public void Initialize(GodFruitNinjaController controller)
        {
            owner = controller;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                if (GameAPP.developerMode && Input.GetKeyDown(KeyCode.F8)) Open();
                return;
            }

            if (owner == null || !owner.DebugReady)
            {
                Close();
                return;
            }
            if (!UIModalInput.CanReceive(root)) return;
            if (Input.GetKeyDown(KeyCode.F8) || Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            refreshTime -= Time.unscaledDeltaTime;
            if (refreshTime <= 0f)
            {
                refreshTime = 0.2f;
                UpdateStatus();
            }
        }

        public void Open()
        {
            if (IsOpen || !GameAPP.developerMode || owner == null || !owner.DebugReady
                || owner.ControlsBlocked || TouchSkillRouter.ModalOpen) return;
            if (root == null) Build();

            resumeScale = Time.timeScale;
            resumeStatus = GameAPP.theGameStatus;
            Time.timeScale = 0f;
            GameAPP.theGameStatus = (int)GameStatus.InInterlude;
            root.gameObject.SetActive(true);
            RenderRows();
            UpdateStatus();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.gameObject.SetActive(false);
            closedFrame = Time.frameCount;
            Time.timeScale = resumeScale;
            GameAPP.theGameStatus = resumeStatus;
        }

        private void OnDisable()
        {
            if (IsOpen) Close();
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
        }

        public string Execute(string text)
        {
            if (!GameAPP.developerMode) return "仅开发者模式可用";
            if (owner == null || owner.Rules == null) return "控制器未就绪";
            if (string.IsNullOrWhiteSpace(text)) return "请输入命令，如 Power 3 / OrbitalStrike 1";
            string[] parts = text.Trim().Split(new[] { ' ', '\t', '=' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "空命令";

            if (string.Equals(parts[0], "orbital", StringComparison.OrdinalIgnoreCase))
            {
                owner.ReadyOrbitalStrike();
                return owner.TryLaunchOrbitalStrike() ? "轨道炮已发射" : "轨道炮冷却已重置";
            }

            if (Enum.TryParse(parts[0], true, out FruitUpgrade upgrade))
            {
                int lvl = parts.Length > 1 && int.TryParse(parts[1], out int parsed) ? parsed : owner.Rules.Level(upgrade) + 1;
                return Change(upgrade, lvl);
            }

            string norm = Normalize(parts[0]);
            foreach (FruitUpgrade u in Enum.GetValues(typeof(FruitUpgrade)))
            {
                if (Matches(u, norm))
                {
                    int lvl = parts.Length > 1 && int.TryParse(parts[1], out int parsed) ? parsed : owner.Rules.Level(u) + 1;
                    return Change(u, lvl);
                }
            }
            return "未找到词条：" + parts[0];
        }

        private string Change(FruitUpgrade upgrade, int level)
        {
            if (!GameAPP.developerMode) return "仅开发者模式可用";
            if (owner == null) return "未初始化";
            bool ok = owner.SetUpgradeLevel(upgrade, Mathf.Clamp(level, 0, 99), quality);
            RenderRows();
            UpdateStatus();
            return ok
                ? $"{FruitNinjaUpgradeCatalog.Name(upgrade)} -> Lv.{owner.Rules.Level(upgrade)} ({quality})"
                : $"无法调整 {FruitNinjaUpgradeCatalog.Name(upgrade)} -> Lv.{level}";
        }

        private static string Normalize(string text)
        {
            return string.IsNullOrEmpty(text) ? string.Empty : text.Trim().ToLowerInvariant();
        }

        private static bool Matches(FruitUpgrade upgrade, string term)
        {
            if (string.IsNullOrEmpty(term)) return true;
            return upgrade.ToString().ToLowerInvariant().Contains(term)
                || FruitNinjaUpgradeCatalog.Name(upgrade).ToLowerInvariant().Contains(term);
        }

        private void Build()
        {
            font = Resources.Load<TMP_FontAsset>("fonts/fzjz Dynamic");
            if (font == null && InGameUI.Instance != null)
                font = InGameUI.Instance.LevelName1 != null ? InGameUI.Instance.LevelName1.font : null;

            var canvasGo = new GameObject("水果忍者词条控制台");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            canvasGo.AddComponent<GraphicRaycaster>();

            root = Rect("Panel", canvasGo.transform, 0f, 0f, 860f, 580f);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.1f, 0.14f, 0.94f);

            Text(root, "水果忍者词条调试台 (F8/Esc关闭)", -220f, 255f, 400f, 36f, 22f);
            Button(root, "CloseBtn", 365f, 255f, 90f, 34f, Close);
            Text(root.Find("CloseBtn"), "关闭", 0f, 0f, 90f, 34f, 18f);

            search = CreateInput(root, "搜索词条...", -230f, 210f, 260f, 34f);
            search.onValueChanged.AddListener(_ => RenderRows());

            command = CreateInput(root, "命令: Power 5 / orbital", 70f, 210f, 260f, 34f);
            Button(root, "ExecBtn", 250f, 210f, 80f, 34f, RunCommand);
            Text(root.Find("ExecBtn"), "执行", 0f, 0f, 80f, 34f, 16f);

            Button(root, "QualityBtn", 365f, 210f, 110f, 34f, () =>
            {
                quality = quality == Quality.Default ? Quality.silver
                    : quality == Quality.silver ? Quality.gold
                    : quality == Quality.gold ? Quality.diamond
                    : Quality.Default;
                if (qualityLabel != null) qualityLabel.text = "品质:" + quality;
            });
            qualityLabel = Text(root.Find("QualityBtn"), "品质:" + quality, 0f, 0f, 110f, 34f, 15f);

            status = Text(root, string.Empty, 0f, 170f, 800f, 30f, 16f);
            result = Text(root, string.Empty, 0f, -255f, 800f, 30f, 16f);

            RectTransform scrollRectRt = Rect("Scroll", root, 0f, -35f, 820f, 380f);
            var scrollImg = scrollRectRt.gameObject.AddComponent<Image>();
            scrollImg.color = new Color(0.04f, 0.05f, 0.08f, 0.85f);
            scrollRectRt.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var scroll = scrollRectRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;

            content = Rect("Content", scrollRectRt, 0f, 0f, 800f, 380f);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            scroll.content = content;
            scroll.viewport = scrollRectRt;

            root.gameObject.SetActive(false);
            UIModalInput.Attach(root.gameObject);
        }

        private void RunCommand()
        {
            if (command == null) return;
            string res = Execute(command.text);
            if (result != null) result.text = res;
        }

        private void UpdateStatus()
        {
            if (status == null || owner == null || owner.Rules == null) return;
            status.text = $"轮次 {owner.Round}/{owner.TotalRounds} | 伤害 {owner.Rules.Damage(MelonKind.Normal, 1f)} | 连击 {owner.Rules.ComboCount} | 坚果 {owner.LivingGuards}/5";
        }

        private void RenderRows()
        {
            if (content == null || owner == null || owner.Rules == null) return;
            for (int i = content.childCount - 1; i >= 0; i--)
                Destroy(content.GetChild(i).gameObject);

            string term = Normalize(search != null ? search.text : string.Empty);
            float y = -22f;
            int idx = 0;
            foreach (FruitUpgrade u in Enum.GetValues(typeof(FruitUpgrade)))
            {
                if (!Matches(u, term)) continue;
                int lvl = owner.Rules.Level(u);
                RectTransform row = Rect("Row_" + u, content, 0f, y, 780f, 32f);
                Text(row, $"{FruitNinjaUpgradeCatalog.Name(u)} ({u})  Lv.{lvl}", -180f, 0f, 400f, 30f, 16f);

                FruitUpgrade captured = u;
                Button plus = Button(row, "Plus", 140f, 0f, 65f, 28f, () =>
                {
                    string msg = Change(captured, owner.Rules.Level(captured) + 1);
                    if (result != null) result.text = msg;
                });
                Text(plus.transform, "+1", 0f, 0f, 65f, 28f, 16f);

                Button minus = Button(row, "Minus", 220f, 0f, 65f, 28f, () =>
                {
                    string msg = Change(captured, Math.Max(0, owner.Rules.Level(captured) - 1));
                    if (result != null) result.text = msg;
                });
                Text(minus.transform, "-1", 0f, 0f, 65f, 28f, 16f);

                y -= 36f;
                idx++;
            }
            content.sizeDelta = new Vector2(800f, Mathf.Max(380f, idx * 36f + 16f));
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        private TextMeshProUGUI Text(Transform parent, string value, float x, float y, float width, float height, float size)
        {
            var rt = Rect("Text", parent, x, y, width, height);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = value;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return tmp;
        }

        private Button Button(Transform parent, string name, float x, float y, float width, float height, UnityAction action)
        {
            var rt = Rect(name, parent, x, y, width, height);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.24f, 0.3f, 0.4f, 1f);
            var btn = rt.gameObject.AddComponent<Button>();
            if (action != null) btn.onClick.AddListener(action);
            return btn;
        }

        private TMP_InputField CreateInput(Transform parent, string hint, float x, float y, float width, float height)
        {
            var rt = Rect("Input", parent, x, y, width, height);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.16f, 0.19f, 0.25f, 1f);
            var input = rt.gameObject.AddComponent<TMP_InputField>();
            TextMeshProUGUI txt = Text(rt, string.Empty, 0f, 0f, width - 12f, height, 15f);
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            TextMeshProUGUI ph = Text(rt, hint, 0f, 0f, width - 12f, height, 15f);
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            ph.color = new Color(1f, 1f, 1f, 0.45f);
            input.textComponent = txt;
            input.placeholder = ph;
            return input;
        }
    }
}
