using System.Collections.Generic;

namespace WalnutTetris
{
    public sealed class WalnutTetrisResolution
    {
        public List<int> ClearedRows { get; } = new List<int>();
        public List<int> RemovedIds { get; } = new List<int>();
        public List<WalnutTetrisNut> FrozenNuts { get; } = new List<WalnutTetrisNut>();
        public List<WalnutTetrisActivation> Activations { get; } = new List<WalnutTetrisActivation>();
        public List<int> CollapseFloor { get; } = new List<int>();

        public int ClearedLines => ClearedRows.Count;
        public bool HasClears => ClearedRows.Count > 0 || Activations.Count > 0;
        public int ScoreGained { get; set; }
        public bool Chain { get; set; }
    }
}
