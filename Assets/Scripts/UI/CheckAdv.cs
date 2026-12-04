using System;
using UnityEngine;

public class CheckAdv : MonoBehaviour
{
    [Serializable]
    private sealed class CampaignProgress
    {
        public CampaignProgress() { }
        public int stage;
        public int run;
    }

    private const string ProgressFile = "classic-adventure-progress.json";
    internal static int CurrentStage { get; private set; } = 1;
    internal static bool ContinueCampaign { get; private set; }

    internal static bool CanEnter(int stage)
    {
        var clears = GameAPP.advLevelCompleted;
        return stage >= 1 && stage <= 45 && (stage == 1 || GameAPP.developerMode
            || (clears != null && stage - 1 < clears.Length && clears[stage - 1]));
    }

    internal static int LoadStage()
    {
        var progress = EvolutionSaveProfiles.Current.LegacySaves().Load<CampaignProgress>(ProgressFile);
        if (progress.stage < 1 || progress.run < 1)
        {
            var clears = GameAPP.advLevelCompleted;
            int stage = 1;
            while (stage <= 45 && clears != null && stage < clears.Length && clears[stage]) stage++;
            progress.stage = stage > 45 ? 1 : stage;
            progress.run = stage > 45 ? 2 : 1;
        }
        CurrentStage = Mathf.Clamp(progress.stage, 1, 45);
        GameAPP.advantureZhouMu = Mathf.Max(1, progress.run);
        return CurrentStage;
    }

    internal static void BeginClassicLevel(int stage, GameObject menu)
    {
        ContinueCampaign = stage == LoadStage() && (menu == null || menu.name == "ClassicAdvantureMenu");
    }

    internal static void RecordVictory(int stage)
    {
        if (stage != CurrentStage) return;
        CurrentStage = stage == 45 ? 1 : stage + 1;
        if (stage == 45) GameAPP.advantureZhouMu++;
        EvolutionSaveProfiles.Current.LegacySaves().TrySave(ProgressFile,
            new CampaignProgress { stage = CurrentStage, run = GameAPP.advantureZhouMu });
    }

    internal static bool ResetCampaign()
    {
        CurrentStage = 1;
        GameAPP.advantureZhouMu = 1;
        return EvolutionSaveProfiles.Current.LegacySaves().TrySave(ProgressFile,
            new CampaignProgress { stage = 1, run = 1 }, preservePrevious: false);
    }

    private void Start()
    {
        var button = GetComponentInChildren<Advanture_Btn>(true);
        if (button != null && button.levelType == (int)LevelType.Advanture && button.buttonNumber > 0)
            gameObject.SetActive(CanEnter(button.buttonNumber));
    }
}
