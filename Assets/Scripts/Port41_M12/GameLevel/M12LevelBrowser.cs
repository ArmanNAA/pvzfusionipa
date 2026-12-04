using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GameLevel
{
    /// <summary>Uses the shared safe-area, virtualized list and routes selected entries to the loader.</summary>
    public sealed class M12LevelBrowser : MonoBehaviour
    {
        private static readonly LevelSource[] Sources = { LevelSource.Explore, LevelSource.IZ, LevelSource.Custom, LevelSource.LegacyText };
        private static readonly string[] Tabs = { "探索", "IZ", "本地自定义", "旧文本" };

        private Button back;
        private bool previewOpen;

        public static void Attach(GameObject menu)
        {
            if (menu == null || menu.GetComponent<M12LevelBrowser>() != null) return;
            var browser = menu.AddComponent<M12LevelBrowser>();
            EvolutionCardPanel.CreateToggle(menu.transform, "关卡浏览", new Vector2(-24f, -24f), browser.Open);
        }

        internal void Open()
        {
            if (previewOpen) return;
            LevelManager.Active();
            IReadOnlyList<LevelEntry> entries = LevelManager.Entries;
            if (entries == null) return;
            // Keep a stable index across tab switches, even if a local save refreshes the catalog.
            var snapshot = new List<LevelEntry>(entries);
            EvolutionCardPanel panel = null;
            panel = EvolutionCardPanel.Open(transform, "关卡浏览", Tabs,
                filter => IndexFor(snapshot, filter),
                index => $"{snapshot[index].Name} · {snapshot[index].SceneType}",
                index => OpenEntry(snapshot[index], panel),
                _ => null, "没有可用条目");
        }

        private static List<int> IndexFor(List<LevelEntry> entries, int source)
        {
            var ids = new List<int>();
            if (source < 0 || source >= Sources.Length) return ids;
            for (int index = 0; index < entries.Count; index++)
                if (entries[index].Source == Sources[source]) ids.Add(index);
            return ids;
        }

        private void OpenEntry(LevelEntry entry, EvolutionCardPanel panel)
        {
            if (entry == null || panel == null || previewOpen) return;
            if (!entry.CanPreview)
            {
                panel.ShowDetail(entry.Name, "此条目只有文本或缺少可预览的场景数据。", null);
                return;
            }

            var canvas = GameAPP.canvasUp != null ? GameAPP.canvasUp : GameAPP.canvas;
            if (canvas == null)
            {
                panel.ShowDetail(entry.Name, "关卡视图的返回界面尚未就绪。", null);
                return;
            }
            if (!LevelManager.TryStartPreview(entry, out _, out string message))
            {
                panel.ShowDetail(entry.Name, string.IsNullOrEmpty(message) ? "场景暂时无法打开。" : message, null);
                return;
            }

            panel.Close();
            previewOpen = true;
            back = EvolutionCardPanel.CreateToggle(canvas.transform, "返回关卡浏览", new Vector2(-24f, -24f), ClosePreview);
            gameObject.SetActive(false);
        }

        private void ClosePreview()
        {
            if (!previewOpen) return;
            previewOpen = false;
            LevelManager.EndPreview();
            if (back != null) Destroy(back.gameObject);
            back = null;
            if (this == null) return;
            gameObject.SetActive(true);
            Open();
        }

        private void OnDestroy()
        {
            if (!previewOpen) return;
            previewOpen = false;
            LevelManager.EndPreview();
            if (back != null) Destroy(back.gameObject);
        }
    }
}
