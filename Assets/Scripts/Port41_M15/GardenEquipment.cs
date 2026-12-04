using UnityEngine;

public class GardenEquipment : MonoBehaviour
{
    private static readonly string[] ResourcePaths =
    {
        "garden/equip/AutoWater", "garden/equip/AutoFertilizer", "garden/equip/AutoBugSpray", "garden/equip/AutoPhonograph"
    };

    public EquipmentData data;
    public Garden garden;
    public GameObject preview;
    public GameObject main;
    [Header("参数")]
    public float timer;
    public float period;

    private SpriteRenderer[] sprites;
    private Color[] originalColors;
    public bool IsHighlighted { get; private set; }

    private void Awake()
    {
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        originalColors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) originalColors[i] = sprites[i].color;
        if (period <= 0f) period = 5f;
    }

    public void HighLight(float light)
    {
        float factor = Mathf.Clamp(light, 0.2f, 2.5f);
        IsHighlighted = !Mathf.Approximately(factor, 1f);
        if (sprites == null) return;
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;
            Color color = originalColors[i];
            sprites[i].color = new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
        }
    }

    public static GardenEquipment SetEquipment(Garden garden, EquipmentData data)
    {
        if (garden == null || garden.tilemap == null || data == null) return null;
        var key = (data.theColumn, data.theRow);
        if (garden.equipments.TryGetValue(key, out var placed) && placed != null) return placed;
        var prefab = Load(data.theEquipmentType);
        if (prefab == null || !prefab.TryGetComponent<GardenEquipment>(out _)) return null;
        var position = garden.tilemap.GetCellCenterWorld(new Vector3Int(key.Item1, key.Item2, 0));
        var instance = Instantiate(prefab, position, Quaternion.identity, garden.transform).GetComponent<GardenEquipment>();
        instance.garden = garden;
        instance.data = data;
        data.set = true;
        if (instance.main != null) instance.main.SetActive(true);
        if (instance.preview != null) instance.preview.SetActive(false);
        garden.equipments[key] = instance;
        return instance;
    }

    public static GameObject SetEquipmentPreview(Garden garden, EquipmentType type)
    {
        var prefab = Load(type);
        if (prefab == null) return null;
        var instance = Instantiate(prefab, garden != null ? garden.transform : null);
        if (instance.TryGetComponent<GardenEquipment>(out var equipment))
        {
            equipment.enabled = false;
            if (equipment.main != null) equipment.main.SetActive(false);
            if (equipment.preview != null) equipment.preview.SetActive(true);
        }
        foreach (var hit in instance.GetComponentsInChildren<Collider2D>(true)) hit.enabled = false;
        return instance;
    }

    public static GameObject SetEquipmentPreviewWithShadow(EquipmentType type)
    {
        var prefab = Load(type);
        if (prefab == null) return null;
        var instance = Instantiate(prefab);
        if (instance.TryGetComponent<GardenEquipment>(out var equipment))
        {
            equipment.enabled = false;
            if (equipment.main != null) equipment.main.SetActive(false);
            if (equipment.preview != null) equipment.preview.SetActive(true);
        }
        foreach (var hit in instance.GetComponentsInChildren<Collider2D>(true)) hit.enabled = false;
        return instance;
    }

    private static GameObject Load(EquipmentType type)
    {
        int index = (int)type;
        return index >= 0 && index < ResourcePaths.Length ? Resources.Load<GameObject>(ResourcePaths[index]) : null;
    }

    protected virtual void TimeUp() { }

    public void UseTool()
    {
        timer = 0f;
        TimeUp();
    }

    private void Update()
    {
        if (garden == null) return;
        timer += Time.deltaTime;
        if (timer < period) return;
        timer = 0f;
        TimeUp();
    }
}
