using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class MagnetBox : Plant
{
    public int value;
    private readonly int outPutCount = 1;
    private TextMeshPro valueText;
    private readonly List<MagnetInterface> interfaces = new List<MagnetInterface>();

    protected override void Awake() { base.Awake(); }
    protected override void Start() { base.Start(); }
    public override void AttributeEvent()
    {
        attributeCountdown = 1f;
        value = Mathf.Max(value, outPutCount);
        if (valueText != null) valueText.text = value.ToString();
    }
    public void AddMagnet(BucketType bucketType, Bucket item) { UseItem(bucketType, item); }
    private void InitValueText()
    {
        if (valueText != null) return;
        valueText = GetComponentInChildren<TextMeshPro>(true);
        if (valueText == null)
        {
            var go = new GameObject("MagnetValueText");
            go.transform.SetParent(transform, false);
            go.transform.position = transform.position + new Vector3(0f, 0.35f, 0f);
            valueText = go.AddComponent<TextMeshPro>();
            valueText.alignment = TextAlignmentOptions.Center;
            valueText.fontSize = 4f;
            valueText.sortingLayerID = SortingLayer.NameToID("plant0");
            valueText.sortingOrder = 50;
            if (valueText.rectTransform != null) valueText.rectTransform.sizeDelta = new Vector2(2f, 1f);
        }
        valueText.text = string.Format("{0}", value);
    }

    private void InterfaceUpdate()
    {
        interfaces.Clear();
        if (board == null || board.plantArray == null) return;
        foreach (var go in board.plantArray)
        {
            if (go != null && go.TryGetComponent<MagnetInterface>(out var mi))
            {
                if (Mathf.Abs(mi.thePlantColumn - thePlantColumn) <= 1 && Mathf.Abs(mi.thePlantRow - thePlantRow) <= 1)
                {
                    interfaces.Add(mi);
                    mi.Supply(Mathf.Max(1, value));
                }
            }
        }
    }

    protected override void Update()
    {
        base.Update();
        if (valueText != null) valueText.text = string.Format("{0}", value);
    }

    public virtual void UpdateMagnetCount(int count)
    {
        var linked = MagnetSystem.GetPlants(this);
        value = Mathf.Max(0, value + count);
        foreach (var p in linked)
            if (p != null && p != this && p.TryGetComponent<MagnetInterface>(out var mi)) mi.Supply(Mathf.Max(1, count));
    }
    public virtual bool UseItem(BucketType type, Bucket bucket) { value++; return true; }
}
