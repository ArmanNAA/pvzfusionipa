using TMPro;
using UnityEngine;

public class EndlessMgr : MonoBehaviour
{
    public int theLevel;

    private void Awake() => RefreshRoundLabel();

    private void Start() => RefreshRoundLabel();

    private void RefreshRoundLabel()
    {
        int maxRound = PlantsInLevel.maxRound;
        if (maxRound > 0 && transform.childCount > 2)
        {
            Transform label = transform.GetChild(2);
            label.gameObject.SetActive(true);
            if (label.TryGetComponent<TextMeshProUGUI>(out var tmp))
                tmp.text = $"{maxRound}轮";
        }
    }
}
