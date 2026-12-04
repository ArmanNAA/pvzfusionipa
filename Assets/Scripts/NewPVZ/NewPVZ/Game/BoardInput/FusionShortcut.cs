using NewPVZ.GameLevel;

namespace NewPVZ.Game.BoardInput
{
    internal sealed class FusionShortcut
    {
        private readonly Card first;
        private readonly Card second;

        internal PlantType Result { get; }
        internal Board Board => first != null ? first.board : (second != null ? second.board : Board.Instance);
        internal int Cost => (first != null ? first.cost : 0) + (second != null ? second.cost : 0);
        internal float Cooldown => first != null && second != null ? UnityEngine.Mathf.Max(first.CD, second.CD) : 0f;
        internal float MaxCooldown => first != null && second != null ? UnityEngine.Mathf.Max(first.maxCD, second.maxCD) : 0f;

        internal FusionShortcut(Card first, Card second, PlantType result)
        {
            this.first = first;
            this.second = second;
            Result = result;
        }

        internal bool CanPick()
        {
            if (first == null || second == null || first == second) return false;
            Board b = Board;
            if (b == null || b.theStatus != BoardStatus.InGame) return false;
            if (first.CD > 0f || second.CD > 0f) return false;
            if (b.theSun < Cost) return false;
            return LevelManager.Instance?.Progress == null || LevelManager.Instance.Progress.IsRecipeUnlocked(Result);
        }

        internal bool CanPlantOn(Grid grid)
        {
            return grid != null &&
                   grid.TryResolvePlantPlacement(Result, out PlantType resolved, out PlantEntity replaced, null) &&
                   resolved == Result &&
                   replaced == null;
        }

        internal void Consume()
        {
            if (first != null) first.CD = first.maxCD;
            if (second != null) second.CD = second.maxCD;
        }
    }
}
