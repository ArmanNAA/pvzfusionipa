using UnityEngine;

public partial class SaveMgr : MonoBehaviour
{
    public static SurvivalData CaptureBoard(int level, int id = -1, string name = "新的存档")
    {
        return new SurvivalData
        {
            name = name,
            savedTime = GameAPP.GetTime(),
            boardData = Board.Instance != null ? SaveBoardData.Capture(Board.Instance) : new SaveBoardData()
        };
    }

    public static void LoadLily(SurvivalData survivalData)
    {
        if (survivalData?.plants == null || CreatePlant.Instance == null || Board.Instance?.gridSystem == null) return;
        foreach (var sp in survivalData.plants)
        {
            if (sp == null) continue;
            var grid = Board.Instance.gridSystem.GetGrid(sp.thePlantColumn, sp.thePlantRow);
            if (grid != null && TypeMgr.IsLily((int)sp.thePlantType))
            {
                var go = CreatePlant.Instance.SetPlant(sp.thePlantColumn, sp.thePlantRow, (int)sp.thePlantType, null, default, isFreeSet: true);
                if (go != null && go.TryGetComponent<Plant>(out var p)) sp.LoadData(p);
            }
        }
    }

    public static void LoadPot(SurvivalData survivalData)
    {
        if (survivalData?.plants == null || CreatePlant.Instance == null || Board.Instance?.gridSystem == null) return;
        foreach (var sp in survivalData.plants)
        {
            if (sp == null) continue;
            var grid = Board.Instance.gridSystem.GetGrid(sp.thePlantColumn, sp.thePlantRow);
            if (grid != null && TypeMgr.IsPot((int)sp.thePlantType))
            {
                var go = CreatePlant.Instance.SetPlant(sp.thePlantColumn, sp.thePlantRow, (int)sp.thePlantType, null, default, isFreeSet: true);
                if (go != null && go.TryGetComponent<Plant>(out var p)) sp.LoadData(p);
            }
        }
    }

    private static void LoadTravelData(SurvivalData survivalData)
    {
        if (survivalData != null) travelData[0] = true;
    }

    public static void SaveTravelRogueCheckpoint(int maxRound, bool latestBackup)
    {
        if (SaveInfo.Instance != null) SaveBoard(Mathf.Max(0, GameAPP.theBoardLevel));
    }
}
