using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class PoleVaultComponent : EntityComponent
    {
        private const float obstacleReach = 1f;
        private const float landingBeforeTallnut = 0.45f;
        private const float blockFrame = 0.65f;
        private const float vaultTimeout = 2.5f;

        private static readonly int hasPole = Animator.StringToHash("hasPole");
        private static readonly int vaulting = Animator.StringToHash("vaulting");
        private static readonly int walk = Animator.StringToHash("walk");
        private static readonly int eatState = Animator.StringToHash("eat");

        [Min(0.5f)]
        [SerializeField]
        private float landingDistanceInCells = 1f;

        public bool HasVaulted { get; private set; }

        private ZombieEntity zombie;
        private Animator animator;
        private EatComponent eat;
        private MovementComponent movement;
        private GameObject pole;
        private GameObject innerArm;
        private int obstacleColumn;
        private float cellWidth = 1.3f;
        private float startX;
        private float targetX;
        private float nextX;
        private float vaultTime;
        private bool landing;
        private bool blockedByTallnut;
        private int nextCue;

        public override string Name => "撑杆跳组件";

        public override void InitComponent()
        {
            zombie = Entity as ZombieEntity;
            if (zombie == null) return;

            animator = zombie.Animator;
            if (zombie.Visual != null)
            {
                Transform rig = zombie.Visual.transform.Find("Rig");
                if (rig != null)
                {
                    Transform poleTf = rig.Find("Pole");
                    if (poleTf != null) pole = poleTf.gameObject;
                    Transform armTf = rig.Find("InnerArm");
                    if (armTf != null) innerArm = armTf.gameObject;
                }
            }

            zombie.RegisterNotice(NoticeType.ZombieLostHead, this);
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType == NoticeType.ZombieLostHead && !HasVaulted)
            {
                if (pole != null) pole.SetActive(false);
                if (innerArm != null) innerArm.SetActive(false);
                animator?.SetBool(hasPole, false);
            }
        }

        public override void OnFixedUpdate(float dt)
        {
            if (zombie == null || !zombie.isActiveAndEnabled || zombie.HasLostHead)
                return;

            if (HasVaulted)
            {
                if (landing)
                {
                    vaultTime += dt;
                    if (vaultTime >= vaultTimeout)
                        FinishVault();
                }
                return;
            }

            GridManager grid = GridManager.Instance;
            if (grid == null) return;

            if (movement == null) movement = zombie.GetEntityComponent<MovementComponent>();
            if (eat == null) eat = zombie.GetEntityComponent<EatComponent>();

            cellWidth = Mathf.Max(0.1f, grid.GetBoundsFromGrid(0, 0).size.x);
            float myX = movement != null && movement.rb != null ? movement.rb.position.x : zombie.transform.position.x;

            PlantEntity obstacle = FindObstacle(grid, myX, obstacleReach * cellWidth);
            if (obstacle == null) return;

            HasVaulted = true;
            landing = true;
            vaultTime = 0f;
            nextCue = 0;
            blockedByTallnut = false;

            obstacleColumn = obstacle.theColumn;
            startX = myX;
            targetX = grid.GetXFromColumn(obstacleColumn) - landingDistanceInCells * cellWidth;
            nextX = startX;

            eat?.SetTarget(null);
            if (movement != null)
                movement.CanMove = false;

            zombie.IsAirborne = true;
            zombie.IgnoresGroundMines = true;

            if (pole != null) pole.SetActive(true);
            animator?.SetBool(hasPole, false);
            animator?.SetTrigger(vaulting);
        }

        public override void OnUpdate(float dt)
        {
            if (!landing || animator == null) return;

            if (animator.IsInTransition(0)) return;
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.shortNameHash == walk || info.shortNameHash == eatState)
                FinishVault();
        }

        internal void UpdateVault(float normalizedTime)
        {
            if (!landing || zombie == null) return;

            if (nextCue == 0 && normalizedTime >= 0.2f)
            {
                nextCue = 1;
                GameAPP.audioManager?.PlaySound(SoundType.GrassStep, 0.5f);
            }
            if (nextCue == 1 && normalizedTime >= 0.4f)
            {
                nextCue = 2;
                GameAPP.audioManager?.PlaySound(SoundType.PoleVault, 0.5f);
            }
            if (!blockedByTallnut && normalizedTime >= blockFrame)
            {
                PlantEntity tallnut = FindTallnut();
                if (tallnut != null)
                {
                    blockedByTallnut = true;
                    targetX = tallnut.transform.position.x + landingBeforeTallnut * cellWidth;
                    GameAPP.audioManager?.PlaySound(SoundType.Bonk, 0.5f);
                    Vector3 starPos = zombie.transform.position;
                    starPos.y += 1.6f;
                    ParticleManager.Instance?.CreateParticle(zombie.board, ParticleType.Star, zombie.theRow, starPos);
                }
            }

            float progress = Mathf.Clamp01(normalizedTime);
            float desiredX = Mathf.Lerp(startX, targetX, progress);
            float deltaX = desiredX - nextX;
            nextX = desiredX;

            if (movement == null) movement = zombie.GetEntityComponent<MovementComponent>();
            if (movement != null && movement.rb != null)
            {
                movement.rb.position += new Vector2(deltaX, 0f);
                zombie.theColumn = GridManager.Instance != null ? GridManager.Instance.GetColumnFromX(nextX) : zombie.theColumn;
            }
            else
            {
                zombie.transform.position += new Vector3(deltaX, 0f, 0f);
            }

            if (normalizedTime >= 1f)
                FinishVault();
        }

        private void FinishVault()
        {
            if (!landing) return;
            landing = false;
            if (zombie != null)
            {
                zombie.IsAirborne = false;
                zombie.IgnoresGroundMines = false;
            }
            if (pole != null) pole.SetActive(false);
            if (innerArm != null) innerArm.SetActive(true);
            if (movement != null) movement.CanMove = true;
        }

        private PlantEntity FindObstacle(GridManager grid, float x, float reach)
        {
            if (zombie == null || zombie.board == null) return null;
            int col = grid.GetColumnFromX(x);
            for (int c = col; c >= Mathf.Max(0, col - 2); c--)
            {
                if (!zombie.board.TryGetGrid(c, zombie.theRow, out Grid g) || g == null) continue;
                foreach (PlantEntity p in g.plants)
                {
                    if (!IsObstacle(p)) continue;
                    float dx = x - p.transform.position.x;
                    if (dx >= 0f && dx <= reach)
                        return p;
                }
            }
            return null;
        }

        private PlantEntity FindTallnut()
        {
            if (zombie == null || zombie.board == null) return null;
            if (!zombie.board.TryGetGrid(obstacleColumn, zombie.theRow, out Grid g) || g == null) return null;
            foreach (PlantEntity p in g.plants)
            {
                if (IsObstacle(p) && p.thePlantType == PlantType.Tallnut)
                    return p;
            }
            return null;
        }

        internal bool ShouldBlockRootMotion() => landing;

        private bool IsObstacle(PlantEntity plant)
        {
            if (plant == null || !plant.isActiveAndEnabled || plant.IsDead || plant.isBeingGrabbed)
                return false;
            PlaceLayer layer = PlantPlacementRules.GetPlaceLayer(plant.thePlantType);
            return layer != PlaceLayer.Pot && layer != PlaceLayer.LilyPad && layer != PlaceLayer.Fly;
        }
    }
}
