using UnityEngine;
using UnityEngine.Rendering;

namespace NewPVZ
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Animator))]
    [RequireComponent(typeof(SortingGroup))]
    public sealed class LawnMower : MonoBehaviour
    {
        private const float entranceSpeed = 3f;
        private const float mowSpeed = 5f;
        private const float exitOffset = 4.35f;

        private Board board;
        private int row;
        private Transform axis;
        private Rigidbody2D rb;
        private Animator anim;
        private float parkingX;
        private float exitX;
        private bool parked;
        private bool started;

        private void Awake()
        {
            axis = transform.Find("Shadow") ?? transform;
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<Animator>();
        }

        internal void Initialize(Board board, int row)
        {
            this.board = board;
            this.row = row;
            started = false;
            parked = false;

            if (GridManager.Instance != null)
            {
                Bounds col0 = GridManager.Instance.GetBoundsFromGrid(0, row);
                int maxCol = board != null && board.grids != null ? board.grids.GetLength(0) - 1 : 8;
                Bounds lastCol = GridManager.Instance.GetBoundsFromGrid(maxCol, row);
                parkingX = col0.min.x - 0.5f;
                exitX = lastCol.max.x + exitOffset;

                Vector3 startPos = EntityManager.Instance != null
                    ? EntityManager.Instance.GetZombiePosition(parkingX - 1.5f, row)
                    : new Vector3(parkingX - 1.5f, col0.center.y, 0f);
                transform.position = startPos;

                SortingGroup sg = GetComponent<SortingGroup>();
                if (sg != null)
                    sg.sortingOrder = GridManager.Instance.GetRowSortingOrder(row) + GridManager.zombieOrder;
            }
        }

        private void Update()
        {
            if (board == null) return;
            if (!parked && !started)
            {
                Vector3 pos = transform.position;
                pos.x = Mathf.MoveTowards(pos.x, parkingX, entranceSpeed * Time.deltaTime);
                transform.position = pos;
                if (Mathf.Approximately(pos.x, parkingX))
                    parked = true;
                return;
            }

            if (started && transform.position.x >= exitX)
            {
                board.mowers.Remove(this);
                Destroy(gameObject);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!isActiveAndEnabled || !parked || board == null || board.boardStatus != BoardStatus.InGame)
                return;

            Rigidbody2D targetRb = other.attachedRigidbody;
            if (targetRb == null || !targetRb.TryGetComponent(out ZombieEntity zombie))
                return;
            if (zombie.board != board || zombie.theRow != row || zombie.team != Team.AI || zombie.IsDead)
                return;

            if (!started)
            {
                if (!zombie.IsThreat) return;
                started = true;
                board.boardSpawner?.MowerStarted(row);
                anim?.SetBool("move", true);
                if (rb != null)
                    rb.velocity = Vector2.right * mowSpeed;
                GameAPP.audioManager?.PlaySound(SoundType.LawnMower, 0.5f);
            }

            if (zombie.Visual != null)
                ParticleManager.Instance?.CreateParticle(board, ParticleType.ZombieBodyPart, row, zombie.Visual.transform.position);
            zombie.Die(ZombieDeathReason.InstantDisappear);
        }
    }
}
