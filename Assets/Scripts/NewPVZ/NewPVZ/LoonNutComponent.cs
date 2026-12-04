using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public class LoonNutComponent : MovementComponent
    {
        private const float hitRowTolerance = 0.1f;
        private ContactFilter2D hitFilter;

        [Tooltip("命中僵尸时触发手动爆炸组件并消失。")]
        public bool ExplodeOnHit;

        private readonly HashSet<GameEntity> hitTargets = new HashSet<GameEntity>();
        private readonly List<Collider2D> hits = new List<Collider2D>();
        private Collider2D[] sensors;
        private DamageComponent damage;
        private ExplosionComponent explosion;
        private float firstRowY;
        private float rowStep = 1.4f;
        private float minY;
        private float maxY;
        private int rowCount = 5;
        private int blockedRow = -1;
        private bool rollSoundPlayed;
        private int hitCount;

        public override string Name => "坚果保龄球组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            if (!Entity.TryGetComponent(out rb) || rb == null)
                rb = Entity.gameObject.AddComponent<Rigidbody2D>();

            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            hitTargets.Clear();
            hitFilter = ZombieEntity.CreateDamageFilter();
            sensors = Entity.GetComponentsInChildren<Collider2D>(true);
            damage = Entity.GetEntityComponent<DamageComponent>();
            explosion = Entity.GetEntityComponent<ExplosionComponent>();

            if (EntityManager.Instance != null)
            {
                firstRowY = EntityManager.Instance.GetPlantPosition(0, 0).y;
                Vector3 nextRow = EntityManager.Instance.GetPlantPosition(0, 1);
                rowStep = Mathf.Abs(nextRow.y - firstRowY);
                if (rowStep < 0.1f) rowStep = 1.4f;
            }

            rowCount = GridManager.Instance != null ? Mathf.Max(1, GridManager.Instance.gridSize.y) : 5;
            minY = Mathf.Min(firstRowY, firstRowY + (rowCount - 1) * (EntityManager.Instance != null && EntityManager.Instance.GetPlantPosition(0, 1).y < firstRowY ? -rowStep : rowStep));
            maxY = Mathf.Max(firstRowY, firstRowY + (rowCount - 1) * (EntityManager.Instance != null && EntityManager.Instance.GetPlantPosition(0, 1).y < firstRowY ? -rowStep : rowStep));
            if (EntityManager.Instance != null && EntityManager.Instance.GetPlantPosition(0, 1).y < firstRowY)
                rowStep = -Mathf.Abs(rowStep);

            CanMove = true;
            rollSoundPlayed = false;
            hitCount = 0;
            blockedRow = -1;

            Entity.Animator?.Play("loon");
            Entity.RegisterNotice(NoticeType.AnimExplode, this);
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType == NoticeType.AnimExplode && !rollSoundPlayed)
            {
                rollSoundPlayed = true;
                GameAPP.audioManager?.PlaySound(SoundType.BowlingRoll, 0.5f);
            }
        }

        public override void OnFixedUpdate(float dt)
        {
            if (rb == null || Entity == null || !Entity.isActiveAndEnabled)
                return;

            if (!CanMove)
            {
                rb.velocity = Vector2.zero;
                return;
            }

            ReflectAtEdges();
            rb.velocity = velocity;

            int prevCol = Entity.theColumn;
            int prevRow = Entity.theRow;
            int newRow = GetCurrentRow();
            Entity.theRow = newRow;
            if (GridManager.Instance != null)
                Entity.theColumn = GridManager.Instance.GetColumnFromX(rb.position.x);

            if (prevCol != Entity.theColumn || prevRow != Entity.theRow)
                UpdatePlantGrid(prevCol, prevRow);

            int hitRow = GetHitRow();
            if (sensors != null)
            {
                for (int i = 0; i < sensors.Length; i++)
                {
                    Collider2D s = sensors[i];
                    if (s == null || !s.enabled || !s.gameObject.activeInHierarchy) continue;
                    hits.Clear();
                    s.OverlapCollider(hitFilter, hits);
                    for (int j = 0; j < hits.Count; j++)
                        TryHitCollider(hits[j], hitRow);
                }
            }
        }

        public new void OnTriggerEnter(Collider2D collider)
        {
            TryHitCollider(collider, GetHitRow());
        }

        private void TryHitCollider(Collider2D collider, int hitRow)
        {
            if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy || Entity == null || !Entity.isActiveAndEnabled)
                return;

            ZombieEntity zombie = collider.GetComponentInParent<ZombieEntity>();
            if (zombie == null || !zombie.isActiveAndEnabled || zombie.IsDead || zombie.team == Entity.team || zombie.board != Entity.board)
                return;

            if (zombie.theRow != hitRow || !hitTargets.Add(zombie))
                return;

            if (ExplodeOnHit && explosion != null)
            {
                float cellWidth = GridManager.Instance != null ? GridManager.Instance.columnWidth : 1.3f;
                explosion.Explode(Entity.transform.position, explosion.radius * cellWidth, ParticleType.CherryExplosion, SoundType.CherryBomb, ZombieDeathReason.Ash);
                return;
            }

            if (zombie.TryGetEntityComponent(out HealthComponent hc) && hc != null)
            {
                float dmg = damage != null ? damage.attackDamage : 1800f;
                hc.TakeDamage(dmg);
            }

            GameAPP.audioManager?.PlaySound(SoundType.BowlingImpact, 0.5f);
            blockedRow = zombie.theRow;
            hitCount++;
            ChangeDirection();
        }

        private int GetCurrentRow()
        {
            if (rb == null || Mathf.Approximately(rowStep, 0f))
                return Entity != null ? Entity.theRow : 0;
            int r = Mathf.RoundToInt((rb.position.y - firstRowY) / rowStep);
            return Mathf.Clamp(r, 0, rowCount - 1);
        }

        private int GetHitRow()
        {
            int cur = GetCurrentRow();
            if (hitCount > 1 && rb != null)
            {
                float targetY = firstRowY + cur * rowStep;
                if (Mathf.Abs(rb.position.y - targetY) > Mathf.Abs(rowStep) * hitRowTolerance)
                    return -1;
            }
            if (cur != blockedRow)
                blockedRow = -1;
            return cur == blockedRow ? -1 : cur;
        }

        private void ChangeDirection()
        {
            if (rb == null) return;
            float speedY = Mathf.Abs(velocity.y) > 0.01f ? Mathf.Abs(velocity.y) : Mathf.Abs(velocity.x) * 0.7f;
            if (velocity.y > 0.01f)
                velocity.y = -speedY;
            else if (velocity.y < -0.01f)
                velocity.y = speedY;
            else
            {
                int row = GetCurrentRow();
                velocity.y = row <= 0 ? (rowStep > 0f ? speedY : -speedY) : (row >= rowCount - 1 ? (rowStep > 0f ? -speedY : speedY) : (Random.value > 0.5f ? speedY : -speedY));
            }
            rb.velocity = velocity;
        }

        private void ReflectAtEdges()
        {
            if (rb == null) return;
            Vector2 p = rb.position;
            if (p.y < minY)
            {
                p.y = minY;
                rb.position = p;
                if (velocity.y < 0f) velocity.y = -velocity.y;
            }
            else if (p.y > maxY)
            {
                p.y = maxY;
                rb.position = p;
                if (velocity.y > 0f) velocity.y = -velocity.y;
            }
        }

        private void UpdatePlantGrid(int previousColumn, int previousRow)
        {
            if (Entity is not PlantEntity plant || Entity.board == null) return;
            int span = PlantPlacementRules.GetColumnSpan(plant.thePlantType);
            for (int i = 0; i < span; i++)
            {
                if (Entity.board.TryGetGrid(previousColumn + i, previousRow, out Grid oldGrid) && oldGrid != null)
                    oldGrid.plants.Remove(plant);
            }
            Entity.board.RegisterPlant(plant);
            Entity.Visual?.SetSortingOrder();
        }
    }
}
