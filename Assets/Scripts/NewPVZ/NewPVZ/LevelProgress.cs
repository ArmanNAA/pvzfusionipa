using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NewPVZ
{
    public class LevelProgress : MonoBehaviour
    {
        private const float progressSpeed = 0.1f;

        public Slider slider;
        public GridLayoutGroup layout;
        public GameObject sampleFlag;

        private readonly List<RectTransform> flagHeads = new List<RectTransform>();
        private int configuredFlagCount = -1;
        private int displayedWave = -1;

        public void OnUpdate(int wave, int maxWave, float dt)
        {
            bool show = maxWave > 0 && wave > 0;
            if (gameObject.activeSelf != show)
                gameObject.SetActive(show);
            if (!show) return;

            int flags = maxWave / 10;
            if (flags != configuredFlagCount)
                RebuildFlags(flags);

            float target = Mathf.Clamp01((float)wave / maxWave);
            if (slider != null)
                slider.value = Mathf.MoveTowards(slider.value, target, progressSpeed * dt);

            if (wave != displayedWave)
            {
                displayedWave = wave;
                for (int i = 0; i < flagHeads.Count; i++)
                {
                    if (flagHeads[i] != null && wave >= (i + 1) * 10)
                    {
                        Vector2 p = flagHeads[i].anchoredPosition;
                        p.y = 8f;
                        flagHeads[i].anchoredPosition = p;
                    }
                }
            }
        }

        private void RebuildFlags(int count)
        {
            configuredFlagCount = count;
            for (int i = 0; i < flagHeads.Count; i++)
            {
                if (flagHeads[i] != null)
                {
                    flagHeads[i].gameObject.SetActive(false);
                    Destroy(flagHeads[i].gameObject);
                }
            }
            flagHeads.Clear();

            if (sampleFlag == null || layout == null) return;
            for (int i = 0; i < count; i++)
            {
                GameObject flag = Instantiate(sampleFlag, layout.transform);
                flag.SetActive(true);
                flag.transform.SetAsFirstSibling();
                if (flag.transform.childCount > 0 && flag.transform.GetChild(0) is RectTransform head)
                    flagHeads.Add(head);
            }

            if (count > 1 && slider != null && slider.transform is RectTransform rt)
                layout.spacing = new Vector2(rt.rect.width / Mathf.Max(1, count), 0f);
        }
    }
}
