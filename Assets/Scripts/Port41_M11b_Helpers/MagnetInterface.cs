using TMPro;
using UnityEngine;

public class MagnetInterface : Plant
{
    public int energy;
    public readonly int fullEnergy = 100;
    private BucketType setType;
    private TextMeshPro valueText;
    private GameObject theBucket;

    protected override void Awake() { base.Awake(); }
    protected override void Start() { base.Start(); }
    public override void AttributeEvent()
    {
        if (GameAPP.theGameStatus != 0) return;
        int magVal = Lawnf.GetMagnetValue(thePlantColumn, thePlantRow);
        int heal = Mathf.Max(15, 15 + magVal * 5 + energy / 10);
        foreach (var p in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p != this && p.thePlantHealth > 0)
            {
                p.Recover(heal);
                p.thePlantAttackCountDown = Mathf.Min(p.thePlantAttackCountDown, 0.25f);
            }
        }
        if (energy > 0) energy = Mathf.Max(0, energy - 10);
        if (valueText != null) valueText.text = energy.ToString();
    }

    public int Supply(int value)
    {
        int add = Mathf.Min(value, Mathf.Max(0, fullEnergy - energy));
        energy += add;
        return add;
    }

    public virtual bool UseItem(BucketType type, Bucket bucket)
    {
        setType = type;
        if (bucket != null) theBucket = bucket.gameObject;
        Supply(25);
        return true;
    }

    private void InitValueText()
    {
        if (valueText != null) return;
        valueText = GetComponentInChildren<TextMeshPro>(true);
        if (valueText == null)
        {
            var go = new GameObject("InterfaceEnergyText");
            go.transform.SetParent(transform, false);
            go.transform.position = transform.position + new Vector3(0f, 0.35f, 0f);
            valueText = go.AddComponent<TextMeshPro>();
            valueText.alignment = TextAlignmentOptions.Center;
            valueText.fontSize = 4f;
            valueText.sortingLayerID = SortingLayer.NameToID("plant0");
            valueText.sortingOrder = 50;
            if (valueText.rectTransform != null) valueText.rectTransform.sizeDelta = new Vector2(2f, 1f);
        }
        valueText.text = string.Format("{0}", energy);
    }

    protected override void Update()
    {
        base.Update();
        if (valueText != null) valueText.text = string.Format("{0}", energy);
    }
}
