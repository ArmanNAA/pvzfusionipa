using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ZombieData", menuName = "游戏数据/僵尸数值")]
public class ZombieDataAsset : ScriptableObject
{
    [Serializable]
    public class ZombieValues
    {
        public string theZombieType;
        public int theAttackDamage;
        public int theMaxHealth;
        public int theFirstArmorMaxHealth;
        public int theSecondArmorMaxHealth;
        public int cost;
        public int summonLevel;
        public int summonWeight;
        public float armor;
        public float cd;
    }

    [InspectorName("包含战斗数值")]
    [SerializeField]
    private bool hasStats;

    [InspectorName("僵尸数值")]
    [SerializeField]
    private ZombieValues data = new ZombieValues();

    [InspectorName("备注")]
    [SerializeField]
    [TextArea]
    private string notes;

    [InspectorName("类型分类")]
    [SerializeField]
    private List<string> categories = new List<string>();

    [InspectorName("两栖水中形态")]
    [SerializeField]
    [Tooltip("Nothing 表示无映射；可选自身，表示原类型本身支持两栖。陆地反向映射自动生成。")]
    private string waterForm;

    public bool HasStats => hasStats;
    public ZombieValues Data => data;
    public string Notes => notes;
    public string RawWaterForm => waterForm;
    public IReadOnlyList<string> Categories => categories;

    public int ZombieTypeId
    {
        get
        {
            string raw = data != null && !string.IsNullOrEmpty(data.theZombieType) ? data.theZombieType : name;
            return TypeConfiguration.ParseZombieTypeId(raw, name, "theZombieType");
        }
    }

    public int WaterFormId
    {
        get
        {
            if (string.IsNullOrEmpty(waterForm) || string.Equals(waterForm, "Nothing", StringComparison.Ordinal))
            {
                return -1;
            }
            return TypeConfiguration.ParseZombieTypeId(waterForm, name, "waterForm");
        }
    }

    public static ZombieDataAsset CreateInMemory(
        string assetName,
        bool hasStatsValue,
        ZombieValues values,
        string notesValue,
        List<string> categoryList,
        string waterFormValue)
    {
        var asset = CreateInstance<ZombieDataAsset>();
        asset.name = assetName;
        asset.hasStats = hasStatsValue;
        asset.data = values ?? new ZombieValues { theZombieType = assetName };
        asset.notes = notesValue ?? string.Empty;
        asset.categories = categoryList ?? new List<string>();
        asset.waterForm = string.IsNullOrEmpty(waterFormValue) ? "Nothing" : waterFormValue;
        return asset;
    }

    public ZombieData CreateRuntimeData()
    {
        int typeId = ZombieTypeId;
        if (typeId < 0)
            throw new InvalidOperationException($"ZombieDataAsset '{name}' has invalid zombie type.");
        var rt = new ZombieData();
        rt.theZombieType = (ZombieType)typeId;
        rt.theAttackDamage = data != null && data.theAttackDamage > 0 ? data.theAttackDamage : 20;
        rt.theMaxHealth = data != null && data.theMaxHealth > 0 ? data.theMaxHealth : 270;
        rt.theSpeed = 1f;
        return rt;
    }
}
