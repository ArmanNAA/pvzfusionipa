using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class ProximityFireRateComponent : EntityComponent
    {
        [Min(0f)]
        public float accelerationStartCells = 4f;
        [Min(0f)]
        public float fullSpeedCells = 1f;
        [Min(0.01f)]
        public float fastestInterval = 0.25f;

        private PotatoMineComponent mine;
        private ZombieEntity target;

        public override string Name => "近距加速组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            mine = Entity.GetEntityComponent<PotatoMineComponent>();
            Entity.RegisterNotice(NoticeType.NearEnermy, this);
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType == NoticeType.NearEnermy && mine != null && mine.enabled && !mine.IsArmed)
                Entity?.Notice(NoticeType.StartShoot);
        }

        internal float GetCooldownRate(float baseInterval)
        {
            if (Entity == null || Entity.board == null || baseInterval <= 0f)
                return 1f;
            if (mine != null && mine.IsArmed)
                return 1f;

            float myX = Entity.transform.position.x;
            float cellWidth = GridManager.Instance != null
                ? Mathf.Max(0.01f, GridManager.Instance.GetBoundsFromGrid(0, 0).size.x)
                : 1f;

            float minDistanceCells = float.PositiveInfinity;
            var zombies = Entity.board.zombies;
            for (int i = 0; i < zombies.Count; i++)
            {
                ZombieEntity z = zombies[i];
                if (z == null || !z.isActiveAndEnabled || !z.IsThreat || z.theRow != Entity.theRow)
                    continue;
                float dist = (z.transform.position.x - myX) / cellWidth;
                if (dist >= 0f && dist < minDistanceCells)
                {
                    minDistanceCells = dist;
                    target = z;
                }
            }

            if (float.IsInfinity(minDistanceCells) || minDistanceCells >= accelerationStartCells)
                return 1f;

            float maxRate = Mathf.Max(1f, baseInterval / Mathf.Max(0.01f, fastestInterval));
            if (minDistanceCells <= fullSpeedCells || accelerationStartCells <= fullSpeedCells)
                return maxRate;

            float t = Mathf.InverseLerp(accelerationStartCells, fullSpeedCells, minDistanceCells);
            return Mathf.Lerp(1f, maxRate, t);
        }
    }
}
