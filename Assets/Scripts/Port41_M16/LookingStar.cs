using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class LookingStar : MonoBehaviour
{
    public struct PreStar
    {
        public int theColumn;
        public int theRow;
        public PlantType thePlantType;
        public GameObject preview;
    }

    // Each entry is the column, row and required plant type. Some cells require two layers.
    private static readonly int[,] Stars =
    {
        {1,2,1085}, {2,2,1081}, {3,0,1081}, {3,1,1104}, {3,2,1084}, {3,3,1104}, {3,4,1081},
        {4,1,1094}, {4,2,1093}, {4,3,1094}, {5,2,1096}, {5,3,1096}, {6,2,1095}, {6,4,1095}
    };

    private static readonly int[,] Nuts =
    {
        {3,0,1004}, {4,0,1006}, {5,0,1003}, {6,0,1010}, {7,0,1012},
        {3,1,1312}, {4,1,1147}, {5,1,1310}, {6,1,1189}, {7,1,1236},
        {3,2,1250}, {4,2,1295}, {5,2,1235}, {6,2,1048}, {7,2,1282},
        {3,3,1309}, {4,3,1256}, {5,3,1255}, {6,3,1257}, {7,3,1279},
        {3,4,1262}, {4,4,1263}, {5,4,1278}, {6,4,1206}, {7,4,1261}
    };

    private static readonly int[,] Fumes =
    {
        {1,0,1298}, {1,1,1245}, {1,2,1428}, {1,3,1312}, {1,4,1362}, {1,5,1458},
        {2,0,7}, {2,1,1023}, {2,2,1025}, {2,3,1037}, {2,4,1043}, {2,5,1070},
        {3,0,1498}, {3,1,1472}, {3,2,1395}, {3,3,1193}, {3,4,1438}, {3,5,1389},
        {4,0,1492}, {4,1,1358}, {4,2,1393}, {4,3,1291}, {4,4,1356}, {4,5,1350}, {4,5,1158},
        {5,0,1369}, {5,1,1493}, {5,1,1346}, {5,2,1172}, {5,3,1453}, {5,4,1447}, {5,5,1196}
    };

    public LookingStar Instance;
    public readonly List<PreStar> preStars = new List<PreStar>();
    public ChallengeLevel level;
    private readonly HashSet<Vector3Int> planted = new HashSet<Vector3Int>();
    private Board board;
    private bool over;

    private void Start()
    {
        Instance = this;
        board = GetComponent<Board>();
        if (board == null) return;
        int[,] pattern;
        switch ((int)level)
        {
            case 107: pattern = Stars; break;
            case 161:
                pattern = Nuts;
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)1006);
                break;
            case 201: pattern = Fumes; break;
            default: return;
        }
        for (int i = 0; i < pattern.GetLength(0); i++)
            SetPlantPreview(pattern[i, 0], pattern[i, 1], (PlantType)pattern[i, 2]);
    }

    private void SetPlantPreview(int column, int row, PlantType type)
    {
        // Card portraits also cover mesh-only plants and have no combat scripts or colliders.
        var preview = new GameObject($"Pattern_{column}_{row}_{type}");
        preview.transform.SetParent(transform, false);
        float x = Lawnf.GetBoxXFromColumn(column);
        float y = board.SceneLayout?.HeightAtX(row, x) ?? Lawnf.GetBoxYFromRow(row);
        preview.transform.position = new Vector3(x, y + 0.3f);
        var renderer = preview.AddComponent<SpriteRenderer>();
        renderer.sprite = Round17MenuBindings.GetPlantPortrait((int)type);
        renderer.color = new Color(1f, 1f, 1f, 0.5f);
        renderer.sortingLayerName = $"plant{board.VisualRow(row)}";
        renderer.sortingOrder = -1;
        if (renderer.sprite != null)
        {
            Vector2 size = renderer.sprite.bounds.size;
            preview.transform.localScale = Vector3.one / Mathf.Max(0.01f, size.x, size.y);
        }
        preStars.Add(new PreStar { theColumn = column, theRow = row, thePlantType = type, preview = preview });
    }

    private void LateUpdate()
    {
        if (over || board == null || board.droppedAwardOrOver || GameAPP.theGameStatus != 0 || preStars.Count == 0)
            return;
        // Both layouts grant the mid-battle seed library, including on standard camera frames.
        if (((int)level == 161 || (int)level == 201) && InGameUI.Instance?.ShowCardBank is GameObject bank
            && !bank.activeSelf)
            bank.SetActive(true);
        planted.Clear();
        foreach (var go in board.plantArray)
            if (go != null && go.TryGetComponent<Plant>(out var plant) && plant.thePlantHealth > 0)
                planted.Add(new Vector3Int(plant.thePlantColumn, plant.thePlantRow, plant.thePlantType));

        bool complete = true;
        foreach (var target in preStars)
        {
            bool matches = planted.Contains(new Vector3Int(target.theColumn, target.theRow, (int)target.thePlantType));
            complete &= matches;
            if (target.preview.activeSelf != matches) continue;
            target.preview.SetActive(!matches);
            if (matches)
            {
                ParticleManager.Instance?.SetParticle(62, target.preview.transform.position, target.theRow);
                GameAPP.PlaySound(125, 0.5f, 1f);
            }
        }
        if (complete && Lawnf.SetAward(board, Vector2.zero, killZombie: true) != null)
        {
            over = true;
            board.droppedAwardOrOver = true;
        }
    }
}
