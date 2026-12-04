using UnityEngine;
using UnityEngine.Rendering;

namespace NewPVZ
{
    [RequireComponent(typeof(Animator), typeof(SortingGroup))]
    public sealed class ZombieAsh : Particle
    {
        [SerializeField] private Transform groundAnchor;
        [Min(0f)]
        [SerializeField] private float endHold = 0.5f;
        [Min(0.1f)]
        [SerializeField] private float fallbackLifetime = 2.5f;

        private SortingGroup sortingGroup;
        private float timeLeft;

        public void FinishAnimation()
        {
            timeLeft = Mathf.Min(timeLeft, Mathf.Max(0f, endHold));
        }

        public override void InitData()
        {
            base.InitData();
            timeLeft = Mathf.Max(0.1f, fallbackLifetime);
        }

        public override void OnUpdate(float dt)
        {
            if (IsReleased) return;
            timeLeft -= dt;
            if (timeLeft <= 0f)
                Die();
        }

        public override void Play()
        {
            base.Play();
            if (groundAnchor != null)
            {
                Vector3 delta = transform.position - groundAnchor.position;
                transform.position += delta;
            }
            if (sortingGroup == null)
                sortingGroup = GetComponent<SortingGroup>();
            if (sortingGroup != null && GridManager.Instance != null)
                sortingGroup.sortingOrder = GridManager.Instance.GetRowSortingOrder(theRow) + GridManager.zombieOrder;
        }
    }
}
