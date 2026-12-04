using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace NewPVZ
{
    public class ParticlePoolManager : IDisposable
    {
        private readonly Board board;
        public Dictionary<ParticleType, ObjectPool<Particle>> pools = new Dictionary<ParticleType, ObjectPool<Particle>>();
        public bool IsDisposed { get; private set; }

        public ParticlePoolManager(Board board)
        {
            this.board = board;
            if (ParticleManager.Instance?.particlePrefabs == null) return;
            foreach (KeyValuePair<ParticleType, Particle> item in ParticleManager.Instance.particlePrefabs)
            {
                ParticleType pType = item.Key;
                pools[pType] = new ObjectPool<Particle>(
                    () => CreateParticle(pType),
                    GetParticle,
                    ReleaseParticle,
                    DestroyParticle,
                    false,
                    16,
                    256);
            }
        }

        private Particle CreateParticle(ParticleType particleType)
        {
            if (ParticleManager.Instance?.particlePrefabs == null ||
                !ParticleManager.Instance.particlePrefabs.TryGetValue(particleType, out Particle prefab) ||
                prefab == null)
            {
                throw new InvalidOperationException($"Missing particle prefab for {particleType}");
            }

            Particle p = UnityEngine.Object.Instantiate(prefab, board != null ? board.transform : null);
            p.gameObject.SetActive(false);
            return p;
        }

        private void GetParticle(Particle obj)
        {
            if (obj != null)
                obj.gameObject.SetActive(true);
        }

        private void ReleaseParticle(Particle obj)
        {
            if (obj == null) return;
            obj.ResetForPool();
            obj.gameObject.SetActive(false);
        }

        private void DestroyParticle(Particle obj)
        {
            if (obj != null)
            {
                obj.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(obj.gameObject);
            }
        }

        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            if (board != null && board.particles != null)
            {
                for (int i = 0; i < board.particles.Count; i++)
                {
                    if (board.particles[i] != null)
                    {
                        board.particles[i].gameObject.SetActive(false);
                        UnityEngine.Object.Destroy(board.particles[i].gameObject);
                    }
                }
                board.particles.Clear();
            }
            foreach (ObjectPool<Particle> pool in pools.Values)
                pool?.Dispose();
            pools.Clear();
        }
    }
}
