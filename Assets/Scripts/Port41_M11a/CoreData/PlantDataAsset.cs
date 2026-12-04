using System;
using System.Collections.Generic;
using PlaceRule;
using Port41.M11a;
using UnityEngine;

[CreateAssetMenu(fileName = "PlantData", menuName = "游戏数据/植物数值")]
public class PlantDataAsset : ScriptableObject
{
    [Serializable]
    public class PlantValues
    {
        public string thePlantType;
        public float attackInterval;
        public float produceInterval;
        public int attackDamage;
        public int maxHealth;
        public float cd;
        public int cost;
    }

    [InspectorName("包含战斗数值")]
    [SerializeField]
    private bool hasStats;

    [InspectorName("植物数值")]
    [SerializeField]
    private PlantValues data = new PlantValues();

    [InspectorName("备注")]
    [SerializeField]
    [TextArea]
    private string notes;

    [InspectorName("种植位置层")]
    [SerializeField]
    private string layer;

    [InspectorName("类型分类")]
    [SerializeField]
    private List<string> categories = new List<string>();

    public bool HasStats => hasStats;
    public PlantValues Data => data;
    public string Notes => notes;
    public string RawLayerName => layer;
    public IReadOnlyList<string> Categories => categories;

    public int PlantTypeId
    {
        get
        {
            string raw = data != null && !string.IsNullOrEmpty(data.thePlantType) ? data.thePlantType : name;
            return TypeConfiguration.ParsePlantTypeId(raw, name, "thePlantType");
        }
    }

    public Layer Layer => TypeConfiguration.ParseEnum<Layer>(string.IsNullOrEmpty(layer) ? "Default" : layer, name, "layer");

    public PlantData.PlantData_ CreateRuntimeData()
    {
        if (data == null)
        {
            throw new InvalidOperationException($"PlantDataAsset '{name}' has null PlantValues.");
        }
        return new PlantData.PlantData_
        {
            attackInterval = data.attackInterval,
            produceInterval = data.produceInterval,
            attackDamage = data.attackDamage,
            plantHealth = data.maxHealth,
            coolDownTime = data.cd,
            cardPrice = data.cost,
        };
    }

    public static PlantDataAsset CreateInMemory(
        string assetName,
        bool hasStatsValue,
        PlantValues values,
        string notesValue,
        string layerValue,
        List<string> categoryList)
    {
        var asset = CreateInstance<PlantDataAsset>();
        asset.name = assetName;
        asset.hasStats = hasStatsValue;
        asset.data = values ?? new PlantValues { thePlantType = assetName };
        asset.notes = notesValue ?? string.Empty;
        asset.layer = string.IsNullOrEmpty(layerValue) ? "Default" : layerValue;
        asset.categories = categoryList ?? new List<string>();
        return asset;
    }
}
