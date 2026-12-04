using UnityEngine;

namespace WalnutTetris
{
    public static class WalnutTetrisText
    {
        public const string menuTitle = "坚果\n俄罗斯方块";
        public const string title = "坚果俄罗斯方块";
        public const string next = "下一个";
        public const string victoryCard = "购买胜利";
        public const string left = "←";
        public const string right = "→";
        public const string rotate = "旋转";
        public const string down = "↓";
        public const string drop = "落下";
        public const string lose = "没有空位了";

        public static string GetStatus(WalnutTetrisRules rules)
        {
            if (rules == null) return string.Empty;
            return $"分数 {rules.Score}\n已消行 {rules.Lines}\n等级 {rules.Level}";
        }

        public static string GetClear(int lines) => $"消除 {lines} 行";
        public static string GetVictoryCost() => $"{WalnutTetrisConfig.victorySunCost} 阳光";
        public static string GetSun(int sun) => $"{sun}";

        public static string GetControls()
        {
            return $"{GetKeyName(WalnutTetrisConfig.leftKey)}/{GetKeyName(WalnutTetrisConfig.rightKey)} 移动　{GetKeyName(WalnutTetrisConfig.rotateKey)} 旋转\n{GetKeyName(WalnutTetrisConfig.softDropKey)} 软降　{GetKeyName(WalnutTetrisConfig.hardDropKey)} 落下";
        }

        private static string GetKeyName(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Space: return "空格";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.DownArrow: return "↓";
                default: return key.ToString();
            }
        }
    }
}
