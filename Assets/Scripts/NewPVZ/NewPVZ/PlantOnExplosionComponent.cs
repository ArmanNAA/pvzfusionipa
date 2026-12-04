using Cysharp.Threading.Tasks;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class PlantOnExplosionComponent : EntityComponent
    {
        public PlantType plantType;
        [Min(0)]
        public int cellRadius;

        public override string Name => "爆炸种植组件";

        public override void InitComponent()
        {
            if (Entity != null && Entity.TryGetEntityComponent(out ExplosionComponent explosion) && explosion != null)
                explosion.Exploded += OnExploded;
        }

        private void OnExploded(Vector3 _)
        {
            if (Entity == null || Entity.board == null) return;
            Board board = Entity.board;
            int col = Entity.theColumn;
            int row = Entity.theRow;
            UniTask.Post(() =>
            {
                if (board != null)
                    PlantAround(board, col, row);
            });
        }

        private void PlantAround(Board board, int centerColumn, int centerRow)
        {
            if (board == null || EntityManager.Instance == null) return;
            for (int r = centerRow - cellRadius; r <= centerRow + cellRadius; r++)
            {
                for (int c = centerColumn - cellRadius; c <= centerColumn + cellRadius; c++)
                {
                    if (board.TryGetGrid(c, r, out Grid grid) && grid != null &&
                        grid.TryResolvePlantPlacement(plantType, out PlantType resolved, out PlantEntity existing))
                    {
                        EntityManager.Instance.CreateResolvedPlant(board, resolved, c, r, existing);
                    }
                }
            }
        }
    }
}
