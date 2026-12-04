using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class PotatoChomperComponent : EntityComponent
    {
        private const int refundCount = 2;
        private const int sunValue = 25;
        private const int mineDelayMs = 500;
        private const float blastRadius = 1f;

        private DamageComponent damage;

        public override string Name => "土豆大嘴花组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            damage = Entity.GetEntityComponent<DamageComponent>();
            if (Entity.TryGetEntityComponent(out ChomperComponent chomper) && chomper != null)
            {
                chomper.SwallowStarted += () => PlantMine().Forget();
            }
            Entity.RegisterNotice(NoticeType.AnimBite, this);
            Entity.RegisterNotice(NoticeType.PlantDied, this);
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (!TryGetBoard(out Board board)) return;
            if (noticeType == NoticeType.AnimBite)
                Explode(board);
            else if (noticeType == NoticeType.PlantDied)
                RefundSun(board);
        }

        private async UniTask PlantMine()
        {
            if (Entity == null) return;
            var token = Entity.GetCancellationTokenOnDestroy();
            bool canceled = await UniTask.Delay(mineDelayMs, cancellationToken: token).SuppressCancellationThrow();
            if (canceled || Entity == null || !Entity.isActiveAndEnabled) return;

            Board board = Entity.board;
            if (board == null || EntityManager.Instance == null) return;

            int col = Entity.theColumn + 1;
            int row = Entity.theRow;
            if (board.TryGetGrid(col, row, out Grid grid) && grid != null &&
                grid.TryResolvePlantPlacement(PlantType.PotatoMine, out PlantType resolved, out PlantEntity existing))
            {
                PlantEntity mine = EntityManager.Instance.CreateResolvedPlant(board, resolved, col, row, existing);
                if (mine != null && mine.TryGetEntityComponent(out PotatoMineComponent pm) && pm != null)
                    pm.SkipBuriedDelay();
            }
        }

        private void Explode(Board board)
        {
            if (Entity == null || board == null) return;
            Bounds b = GridManager.Instance != null
                ? GridManager.Instance.GetBoundsFromGrid(Entity.theColumn, Entity.theRow)
                : new Bounds(Entity.transform.position, Vector3.one);

            Vector3 center = Entity.transform.position + Vector3.right * (b.size.x * 0.25f);
            float worldRadius = blastRadius * b.size.x;
            float dmg = damage != null ? damage.attackDamage : 1800f;

            HashSet<HealthComponent> targets = ExplosionComponent.FindTargets(Entity, center, worldRadius, 0);
            foreach (HealthComponent hc in targets)
            {
                hc?.TakeDamage(dmg, ZombieDeathReason.Ash, ShieldDamageMode.Bypass, true);
            }

            ExplosionComponent.PlayEffects(board, Entity.theRow, center, ParticleType.LittleCherryExplosion, SoundType.CherryBomb);
        }

        private void RefundSun(Board board)
        {
            if (Entity == null || ParticleManager.Instance == null) return;
            Vector3 pos = Entity.transform.position;
            Camera cam = board != null ? board.boardCamera : null;
            for (int i = 0; i < refundCount; i++)
            {
                Particle p = ParticleManager.Instance.CreateParticle(board, ParticleType.Sun, Entity.theRow, pos);
                if (p is Sun sun)
                    sun.BeginThrow(sunValue, cam);
            }
        }

        private bool TryGetBoard(out Board board)
        {
            board = Entity != null ? Entity.board : null;
            return board != null;
        }
    }
}
