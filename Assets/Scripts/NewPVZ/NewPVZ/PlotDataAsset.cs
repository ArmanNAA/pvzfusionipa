using System.Collections.Generic;
using NewPVZ.GameLevel;
using UnityEngine;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "NewPlot", menuName = "配置文件/剧情")]
    public class PlotDataAsset : ScriptableObject
    {
        public Level level;
        [TextArea] public List<string> startPolts = new List<string>(0);
        [TextArea] public List<string> endPolts = new List<string>(0);
    }
}
