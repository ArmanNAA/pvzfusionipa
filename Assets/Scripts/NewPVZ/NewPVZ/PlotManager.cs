using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using NewPVZ.GameLevel;
using UnityEngine;

namespace NewPVZ
{
    public class PlotManager : Singleton<PlotManager>
    {
        public readonly Dictionary<Level, PlotDataAsset> plots = new Dictionary<Level, PlotDataAsset>();

        public PlotManager()
        {
            PlotDataAsset[] loaded = Resources.LoadAll<PlotDataAsset>("plot");

            if (loaded != null)
            {
                foreach (PlotDataAsset asset in loaded)
                {
                    if (asset != null)
                        plots[asset.level] = asset;
                }
            }
        }

        public async UniTask StartPlot(LevelData level, bool end, CancellationToken cancellationToken)
        {
            if (level == null) return;

            if (end)
            {
                // The trophy opens the plot after victory has already been recorded.
                bool basePlantReward = level.UnlockedReward is PlantType plant && DaytimeProgress.BasicPlants.Contains(plant);
                if (level.IsNight || (!basePlantReward && level.TheLevel != Level.Day10))
                    return;
            }
            else if (level.IgnorePlot || (level.TheLevel != Level.Day10 &&
                GameAPP.levelManager?.Progress.IsLevelCompleted(level.TheLevel) == true))
            {
                return;
            }

            if (!plots.TryGetValue(level.TheLevel, out PlotDataAsset asset) || asset == null)
                return;

            List<string> lines = end ? asset.endPolts : asset.startPolts;
            if (lines == null || lines.Count == 0)
                return;

            cancellationToken.ThrowIfCancellationRequested();
            if (GameAPP.UIManager?.Push(MenuType.PlotMenu) is not PlotMenu menu)
                return;

            if (!menu.SetLevel(level.TheLevel, end))
                return;

            menu.Show();
            GameAPP.audioManager?.PlayMusic(MusicType.MainMenu, null);

            while (menu != null)
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
        }
    }
}
