using UnityEngine;
using UnityEngine.Rendering;

namespace NewPVZ
{
    [DisallowMultipleComponent]
    public sealed class EntityVisual : MonoBehaviour
    {
        public const string ObjectName = "Visual";

        [SerializeField] private Transform motionRoot;
        [SerializeField] private GameEntity entity;
        [SerializeField] private bool preserveSpriteMaterials;

        private Animator animator;
        private Rigidbody2D rootBody;
        private SortingGroup sortingGroup;
        private Vector2 pendingRootMotion;

        public Transform shoot;
        public Transform producePoint;
        public Transform Shoot => shoot;
        public Transform ProducePoint => producePoint;
        public Transform bitePoint;
        public SpriteRenderer shadow;

        public Animator Animator
        {
            get
            {
                if (animator == null)
                    animator = GetComponent<Animator>();
                return animator;
            }
        }

        public Transform MotionRoot => motionRoot != null ? motionRoot : transform;
        internal bool PreserveSpriteMaterials => preserveSpriteMaterials;

        public void Bind(GameEntity owner, Transform root)
        {
            entity = owner;
            motionRoot = root;
            if (root != null)
            {
                if (!root.TryGetComponent(out sortingGroup))
                    sortingGroup = root.gameObject.AddComponent<SortingGroup>();
                rootBody = root.GetComponent<Rigidbody2D>();
            }
        }

        private void Awake()
        {
            if (entity == null)
                entity = GetComponentInParent<GameEntity>();
            Transform root = MotionRoot;
            if (root != null)
            {
                if (!root.TryGetComponent(out sortingGroup))
                    sortingGroup = root.gameObject.AddComponent<SortingGroup>();
                rootBody = root.GetComponent<Rigidbody2D>();
                if (sortingGroup != null)
                    sortingGroup.sortAtRoot = true;
            }
            if (shadow == null)
            {
                Transform shadowTf = transform.Find("Shadow");
                if (shadowTf != null)
                    shadow = shadowTf.GetComponent<SpriteRenderer>();
            }
        }

        public void SetSortingOrder()
        {
            if (sortingGroup == null || entity == null || GridManager.Instance == null)
                return;

            if (entity is PlantEntity plant)
            {
                int layerOrder = (int)PlantPlacementRules.GetPlaceLayer(plant.thePlantType);
                sortingGroup.sortingOrder = GridManager.Instance.GetPlantSortingOrder(plant.theColumn, plant.theRow, layerOrder);
            }
            else if (entity is ZombieEntity)
            {
                sortingGroup.sortingOrder = GridManager.Instance.GetRowSortingOrder(entity.theRow) + GridManager.zombieOrder;
            }
            else if (entity is BulletEntity)
            {
                sortingGroup.sortingOrder = GridManager.Instance.GetRowSortingOrder(entity.theRow) + GridManager.projectileOrder;
            }
        }

        private void OnAnimatorMove()
        {
            if (!Application.isPlaying) return;
            Animator anim = Animator;
            Transform root = MotionRoot;
            if (anim == null || !anim.applyRootMotion || root == null) return;

            Vector3 delta = anim.deltaPosition;
            if (entity != null && entity.TryGetEntityComponent(out PoleVaultComponent pv) && pv.ShouldBlockRootMotion())
                return;

            if (rootBody != null)
                pendingRootMotion += new Vector2(delta.x, delta.y);
            else
                root.position += delta;
        }

        private void FixedUpdate()
        {
            if (pendingRootMotion == Vector2.zero) return;
            Vector2 move = pendingRootMotion;
            pendingRootMotion = Vector2.zero;
            if (rootBody != null)
                rootBody.position += move;
            else if (MotionRoot != null)
                MotionRoot.position += new Vector3(move.x, move.y, 0f);
        }

        private void OnDisable()
        {
            pendingRootMotion = Vector2.zero;
        }

        private GameEntity ResolveEntity()
        {
            if (entity == null) entity = GetComponentInParent<GameEntity>();
            return entity;
        }

        public void AnimShoot() => ResolveEntity()?.Notice(NoticeType.AnimShoot);
        public void AnimShoot2() => ResolveEntity()?.Notice(NoticeType.AnimShoot2);
        public void AnimExplode() => ResolveEntity()?.Notice(NoticeType.AnimExplode);
        public void AnimMineArmed() => ResolveEntity()?.Notice(NoticeType.AnimMineArmed);
        public void animeat() => ResolveEntity()?.Notice(NoticeType.AnimEat);
        public void AnimBite() => ResolveEntity()?.Notice(NoticeType.AnimBite);
        public void AnimSpit() => ResolveEntity()?.Notice(NoticeType.AnimSpit);
        public void AnimBurrowDirt() => ResolveEntity()?.Notice(NoticeType.AnimBurrowDirt);
        public void AnimSubmerged() => ResolveEntity()?.Notice(NoticeType.AnimSubmerged);
        public void AnimResurfaced() => ResolveEntity()?.Notice(NoticeType.AnimResurfaced);
        public void AnimNewspaperAngry() => ResolveEntity()?.Notice(NoticeType.AnimNewspaperAngry);
        public void AnimFall() => GameAPP.audioManager?.PlaySound(SoundType.ZombieFall);

        public void AnimDeathEnd()
        {
            if (ResolveEntity() is ZombieEntity zombie)
                zombie.FinishDeath();
        }
    }
}
