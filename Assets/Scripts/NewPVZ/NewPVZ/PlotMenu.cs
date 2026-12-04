using System.Collections.Generic;
using NewPVZ.GameLevel;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewPVZ
{
    public class PlotMenu : BaseMenu, IPointerClickHandler, IEventSystemHandler
    {
        private const float waitTime = 0.5f;
        private const int charactersPerSecond = 30;

        public PlotDataAsset plotData;
        public TextMeshProUGUI textMesh;
        public TextMeshProUGUI continueTip;
        public TheButton skipButton;

        private readonly List<string> currentTexts = new List<string>();
        private int index;
        private float showStartedAt;
        private float showTime;
        private bool showOver;
        private int totalCharacters;
        private bool closing;

        private int LastIndex => currentTexts.Count - 1;

        public override void BindingButtons()
        {
            skipButton?.onClick?.AddListener(Close);
        }

        private void Update()
        {
            showTime = Time.realtimeSinceStartup - showStartedAt;
            if (!showOver && textMesh != null)
            {
                int visible = Mathf.FloorToInt(showTime * charactersPerSecond);
                if (visible >= totalCharacters)
                    visible = totalCharacters;
                textMesh.maxVisibleCharacters = visible;
                if (textMesh.maxVisibleCharacters >= totalCharacters)
                    CompleteText();
            }
            if (continueTip != null)
                continueTip.enabled = showTime > waitTime;
        }

        public void Show()
        {
            if (currentTexts.Count == 0)
            {
                Close();
                return;
            }
            index = 0;
            showTime = 0f;
            showOver = false;
            if (continueTip != null)
            {
                continueTip.enabled = false;
                continueTip.text = "点击显示全文";
            }
            if (textMesh != null)
            {
                textMesh.maxVisibleCharacters = 0;
                textMesh.text = currentTexts[index];
                textMesh.ForceMeshUpdate();
                totalCharacters = textMesh.textInfo.characterCount;
            }
            showStartedAt = Time.realtimeSinceStartup;
        }

        public void ShowNext()
        {
            if (index >= LastIndex)
            {
                Close();
                return;
            }
            index++;
            showTime = 0f;
            showOver = false;
            if (continueTip != null)
            {
                continueTip.enabled = false;
                continueTip.text = "点击显示全文";
            }
            if (textMesh != null)
            {
                textMesh.maxVisibleCharacters = 0;
                textMesh.text = currentTexts[index];
                textMesh.ForceMeshUpdate();
                totalCharacters = textMesh.textInfo.characterCount;
            }
            showStartedAt = Time.realtimeSinceStartup;
        }

        private void CompleteText()
        {
            showOver = true;
            if (textMesh != null)
                textMesh.maxVisibleCharacters = totalCharacters;
            if (continueTip != null)
                continueTip.text = "点击继续";
        }

        private void Close()
        {
            if (closing) return;
            closing = true;
            if (GameAPP.UIManager != null && GameAPP.UIManager.Current == this)
            {
                Interactable = false;
                Pop();
            }
        }

        public bool SetLevel(Level level, bool end)
        {
            currentTexts.Clear();
            if (PlotManager.Instance == null || !PlotManager.Instance.plots.TryGetValue(level, out plotData) || plotData == null)
            {
                Debug.LogWarning(string.Format("没有找到{0}的剧情文件", level));
                return false;
            }
            List<string> source = end ? plotData.endPolts : plotData.startPolts;
            if (source == null || source.Count == 0)
            {
                Debug.LogWarning(string.Format("{0}的剧情文本为空", level));
                return false;
            }
            currentTexts.AddRange(source);
            return true;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!Interactable) return;
            if (showOver)
                ShowNext();
            else
                CompleteText();
        }
    }
}
