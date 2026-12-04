using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;

namespace NewPVZ
{
    [DisallowMultipleComponent]
    public class Particle : MonoBehaviour
    {
        public ParticleType particleType;
        public ParticleSystem particle;
        public Board board;
        public UnityEngine.Pool.ObjectPool<Particle> pool;
        public int theRow;

        public bool IsReleased { get; private set; }

        [SerializeField] private SortingGroup rowSortingGroup;
        private ParticleSystem[] systems;
        private ParticleSystemRenderer[] renderers;
        private int[] rendererOrders;
        private Vector3 initialScale = Vector3.one;
        private Quaternion initialRotation = Quaternion.identity;
        private bool cached;

        private void Awake()
        {
            CacheParticle();
        }

        private void CacheParticle()
        {
            if (cached) return;
            cached = true;
            initialScale = transform.localScale;
            initialRotation = transform.localRotation;
            if (particle == null)
                particle = GetComponent<ParticleSystem>();
            systems = GetComponentsInChildren<ParticleSystem>(true);
            renderers = GetComponentsInChildren<ParticleSystemRenderer>(true);
            rendererOrders = new int[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                rendererOrders[i] = renderers[i] != null ? renderers[i].sortingOrder : 0;
        }

        public virtual void InitData()
        {
            CacheParticle();
            IsReleased = false;
            StopAndClear();
            transform.localScale = initialScale;
            transform.localRotation = initialRotation;
        }

        public virtual void Play()
        {
            CacheParticle();
            int baseOrder = GridManager.Instance != null
                ? GridManager.Instance.GetRowSortingOrder(theRow) + GridManager.particleOrder
                : 0;
            if (rowSortingGroup != null)
            {
                rowSortingGroup.sortingOrder = baseOrder;
            }
            else if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                        renderers[i].sortingOrder = baseOrder + rendererOrders[i];
                }
            }
            if (systems != null)
            {
                for (int i = 0; i < systems.Length; i++)
                {
                    if (systems[i] != null)
                        systems[i].Play(true);
                }
            }
        }

        public virtual void OnUpdate(float dt)
        {
            if (IsReleased || !isActiveAndEnabled) return;
            if (systems != null)
            {
                for (int i = 0; i < systems.Length; i++)
                {
                    if (systems[i] != null && systems[i].IsAlive(true))
                        return;
                }
            }
            Die();
        }

        public void Die()
        {
            if (IsReleased) return;
            IsReleased = true;
            board?.particles.Remove(this);
            StopAndClear();
            if (pool != null)
                pool.Release(this);
            else
                Destroy(gameObject);
        }

        internal virtual void ResetForPool()
        {
            CacheParticle();
            StopAndClear();
            transform.localScale = initialScale;
            transform.localRotation = initialRotation;
        }

        private void StopAndClear()
        {
            if (systems == null) return;
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] != null)
                    systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void OnDestroy()
        {
            board?.particles.Remove(this);
        }
    }
}
