using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public class MovementComponent : EntityComponent
    {
        public Rigidbody2D rb;
        public bool CanMove { get; set; } = true;
        public Vector2 velocity;
        public Vector2 acceleration;

        public override string Name => "移动组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            if (!Entity.TryGetComponent(out rb) || rb == null)
                rb = Entity.gameObject.AddComponent<Rigidbody2D>();

            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        public void Move(Vector2 position)
        {
            if (!CanMove || rb == null) return;
            rb.position += position;
            UpdateGridPosition();
        }

        public override void OnFixedUpdate(float dt)
        {
            if (rb == null) return;
            if (CanMove)
            {
                velocity += acceleration * dt;
                rb.velocity = velocity;
                UpdateGridPosition();
            }
            else
            {
                rb.velocity = Vector2.zero;
            }
        }

        private void UpdateGridPosition()
        {
            if (Entity == null || rb == null) return;
            GridManager grid = GridManager.Instance;
            if (grid == null) return;

            Vector2 pos = rb.position;
            Entity.theColumn = grid.GetColumnFromX(pos.x);
            Entity.theRow = grid.GetRowFromY(pos.y);

            if (Entity.theColumn < -1 || Entity.theColumn > grid.gridSize.x)
            {
                if (Entity is ZombieEntity zombie && Entity.board != null && Entity.theColumn < -1 && Entity.board.TryLoseFromZombie(zombie))
                    return;
                Entity.Die();
            }
        }
    }
}
