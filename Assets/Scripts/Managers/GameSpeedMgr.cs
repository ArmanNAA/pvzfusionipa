using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameSpeedMgr : MonoBehaviour
{
    private static readonly float[] Gears = { 0.1f, 0.2f, 0.5f, 0.75f, 1f, 1.5f, 2f, 3f };
    private TextMeshProUGUI label;
    private Slider slider;

    public static float Normalize(float speed) =>
        speed > 0f && !float.IsInfinity(speed) ? speed : 1f;

    private void Start()
    {
        slider = GetComponent<Slider>();
        if (slider == null) return;
        var authoredLabel = transform.Find("text");
        label = authoredLabel != null ? authoredLabel.GetComponent<TextMeshProUGUI>() : null;
        if (label == null) label = GetComponentInChildren<TextMeshProUGUI>(true);
        slider.minValue = 0f;
        slider.maxValue = Gears.Length - 1;
        slider.wholeNumbers = true;

        GameAPP.gameSpeed = Normalize(GameAPP.gameSpeed);
        int index = 0;
        for (int i = 1; i < Gears.Length; i++)
            if (Mathf.Abs(Gears[i] - GameAPP.gameSpeed) < Mathf.Abs(Gears[index] - GameAPP.gameSpeed))
                index = i;
        slider.SetValueWithoutNotify(index);
        RefreshLabel(GameAPP.gameSpeed);
        slider.onValueChanged.AddListener(ChangeGear);
    }

    private void ChangeGear(float value)
    {
        int index = Mathf.Clamp(Mathf.RoundToInt(value), 0, Gears.Length - 1);
        GameAPP.gameSpeed = Gears[index];
        RefreshLabel(GameAPP.gameSpeed);
    }

    private void RefreshLabel(float speed)
    {
        if (label != null) label.text = $"速度x{speed:F2}";
    }

    private void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(ChangeGear);
    }
}
