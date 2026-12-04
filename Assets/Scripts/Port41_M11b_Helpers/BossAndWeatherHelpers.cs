using System.Collections.Generic;
using UnityEngine;

public class UltimateFootballDrownBossEffect : MonoBehaviour
{
    private float duration = 0.25f;
    private float elapsed;
    private LineRenderer glow;
    private LineRenderer core;
    private Material lightningMaterial;
    private readonly List<SpriteRenderer> ghosts = new List<SpriteRenderer>();

    public bool IsAfterimage => ghosts.Count > 0;

    public static UltimateFootballDrownBossEffect Afterimage(Zombie zombie, Transform parent, int row)
    {
        var go = new GameObject("BossAfterimage");
        if (parent != null) go.transform.SetParent(parent, false);
        var eff = go.AddComponent<UltimateFootballDrownBossEffect>();
        eff.duration = 0.22f;
        if (zombie != null)
        {
            go.transform.SetPositionAndRotation(zombie.transform.position, zombie.transform.rotation);
            go.transform.localScale = zombie.transform.lossyScale;
            foreach (var sr in zombie.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!sr.enabled) continue;
                var child = new GameObject(sr.name);
                child.transform.SetParent(go.transform, false);
                child.transform.position = sr.transform.position;
                child.transform.rotation = sr.transform.rotation;
                child.transform.localScale = sr.transform.lossyScale;
                var copy = child.AddComponent<SpriteRenderer>();
                copy.sprite = sr.sprite;
                copy.flipX = sr.flipX;
                copy.flipY = sr.flipY;
                copy.sortingLayerName = sr.sortingLayerName;
                copy.sortingOrder = Mathf.Max(0, sr.sortingOrder - 1);
                copy.color = new Color(0.5f, 0.85f, 1f, 0.45f);
                eff.ghosts.Add(copy);
            }
        }
        return eff;
    }

    public static UltimateFootballDrownBossEffect Lightning(Transform parent, Vector3 start, Vector3 end, int row, float duration, float width)
    {
        var go = new GameObject("BossLightning");
        if (parent != null) go.transform.SetParent(parent, false);
        var eff = go.AddComponent<UltimateFootballDrownBossEffect>();
        eff.duration = Mathf.Max(0.08f, duration);
        eff.glow = eff.MakeLine("Glow", row, width * 2f, new Color(0.35f, 0.85f, 1f, 0.55f), start, end);
        eff.core = eff.MakeLine("Core", row, width, Color.white, start, end);
        return eff;
    }

    private LineRenderer MakeLine(string n, int row, float width, Color color, Vector3 s, Vector3 e)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 4;
        lr.widthMultiplier = width;
        lr.startColor = color;
        lr.endColor = color;
        lr.sortingLayerName = $"particle{Mathf.Clamp(row, 0, 5)}";
        lr.sortingOrder = (row + 1) * 100 + 20;
        if (lightningMaterial == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader != null) lightningMaterial = new Material(shader);
        }
        if (lightningMaterial != null) lr.sharedMaterial = lightningMaterial;
        Vector3 mid1 = Vector3.Lerp(s, e, 0.33f) + (Vector3)Random.insideUnitCircle * 0.25f;
        Vector3 mid2 = Vector3.Lerp(s, e, 0.66f) + (Vector3)Random.insideUnitCircle * 0.25f;
        lr.SetPositions(new[] { s, mid1, mid2, e });
        return lr;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
        foreach (var sr in ghosts)
            if (sr != null) { var c = sr.color; c.a = 0.45f * (1f - t); sr.color = c; }
        if (elapsed >= duration) Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (lightningMaterial != null) Destroy(lightningMaterial);
    }

    private void RefreshBolt()
    {
        LineRenderer lr = glow != null ? glow : core;
        if (lr == null) lr = GetComponent<LineRenderer>();
        if (lr == null) return;
        int count = Mathf.Max(2, lr.positionCount);
        lr.positionCount = count;
        Vector3 origin = transform.position;
        Vector3 end = origin + Vector3.left * 3.5f;
        for (int i = 0; i < count; i++)
        {
            float t = count > 1 ? (float)i / (count - 1) : 0f;
            Vector3 p = Vector3.Lerp(origin, end, t);
            if (i > 0 && i < count - 1) p.y += Random.Range(-0.3f, 0.3f);
            lr.SetPosition(i, p);
        }
        if (core != null && core != lr)
        {
            core.positionCount = lr.positionCount;
            for (int i = 0; i < lr.positionCount; i++) core.SetPosition(i, lr.GetPosition(i));
        }
    }
}

public class LoonManager : MonoBehaviour
{
    private static readonly Dictionary<MixData.PlantType, string> LoonNutDic = new Dictionary<MixData.PlantType, string>
    {
        { (MixData.PlantType)1048, "board/loon/LoonCaltropNut" },
        { (MixData.PlantType)1003, "board/loon/LoonCherryNut" },
        { (MixData.PlantType)1012, "board/loon/LoonChomperNut" },
        { (MixData.PlantType)1236, "board/loon/LoonDoomNut" },
        { (MixData.PlantType)1235, "board/loon/LoonFireNut" },
        { (MixData.PlantType)1147, "board/loon/LoonHypnoNut" },
        { (MixData.PlantType)1189, "board/loon/LoonIceNut" },
        { (MixData.PlantType)1215, "board/loon/LoonPortalNut" },
        { (MixData.PlantType)1250, "board/loon/LoonSquashNut" },
        { (MixData.PlantType)3, "board/loon/LoonWallNut" },
        { (MixData.PlantType)1006, "board/loon/LoonSunNut" },
        { (MixData.PlantType)931, "board/loon/LoonObsidianWallNut" },
    };

    public static LoonManager Instance;
    private void Awake() { Instance = this; }

    public static bool HasRollingPrefab(MixData.PlantType type) =>
        LoonNutDic.TryGetValue(type, out var path) && Resources.Load<GameObject>(path)?.GetComponent<LoonNut>() != null;

    private static bool ContainsCell(Board board, int column, int row) =>
        board != null && column >= 0 && column < board.columnNum && row >= 0 && row < board.roadNum;

    internal static bool CanLaunch(Board board, int column, int row, MixData.PlantType type) =>
        ContainsCell(board, column, row) && column < (board.config?.redLineColumn ?? 2) && HasRollingPrefab(type);

    internal static void ShowLaunchLine(Board board)
    {
        if (board == null || !board.boardTag.isLoonGame) return;
        if (board.GetComponent<LoonManager>() == null)
            Instance = board.gameObject.AddComponent<LoonManager>();
        if (board.SceneLayout == null) return;
        var layout = board.SceneLayout;
        int redColumn = board.config?.redLineColumn ?? 2;
        if (redColumn <= 0 || redColumn >= layout.Columns) return;
        var prefab = Resources.Load<GameObject>("background/mapitem/RedLine");
        if (prefab == null) return;
        float x = layout.WorldX(redColumn) - layout.ColumnWidth * .5f;
        float y = (layout.VisualCellCenter(redColumn, 0).y + layout.VisualCellCenter(redColumn, layout.Rows - 1).y) * .5f;
        var line = Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity, board.transform);
        line.name = "RedLine";
        if (line.TryGetComponent<SpriteRenderer>(out var sprite) && sprite.bounds.size.y > 0f)
        {
            var scale = line.transform.localScale;
            scale.y *= layout.RowHeight * layout.Rows / sprite.bounds.size.y;
            line.transform.localScale = scale;
        }
    }

    public static LoonNut GetLoon(Board board, int theColumn, int theRow, MixData.PlantType thePlantType)
    {
        if (!ContainsCell(board, theColumn, theRow) || !LoonNutDic.TryGetValue(thePlantType, out string path))
            return null;
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null || !prefab.TryGetComponent<LoonNut>(out _)) return null;

        Vector3 pos = board.SceneLayout != null
            ? (Vector3)board.SceneLayout.CellToWorld(theColumn, theRow)
            : new Vector3(-4.8f + theColumn * 1.35f, 2.3f - theRow * (board.roadNum == 6 ? 1.45f : 1.67f), 0f);
        pos.y += 0.3f;
        if (CreatePlant.Instance != null && CreatePlant.Instance.GetPot(theColumn, theRow)
            && !TypeMgr.IsPot((int)thePlantType))
            pos.y += 0.1f;
        var instance = Instantiate(prefab, pos, Quaternion.identity, board.transform);
        var loon = instance.GetComponent<LoonNut>();
        loon.Initialize(board, theRow, thePlantType, 370);

        GameAPP.PlaySound(22);
        CreateParticle.SetParticle(1, pos, theRow, true);
        return loon;
    }

    public static GameObject GetLoon(int row = 0)
    {
        return GetLoon(Board.Instance, 0, row, (MixData.PlantType)931)?.gameObject;
    }
}

