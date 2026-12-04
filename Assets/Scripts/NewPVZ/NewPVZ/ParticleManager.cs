using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace NewPVZ
{
    public class ParticleManager : Singleton<ParticleManager>
    {
        public Dictionary<ParticleType, Particle> particlePrefabs;

        public ParticleManager()
        {
            particlePrefabs = Lawnf.GetDict<ParticleType, Particle>("gameentity/particle/prefabs/", false);
        }

        public Particle CreateParticle(Board board, ParticleType particleType, int theRow, Vector3 position)
        {
            if (board == null)
                throw new ArgumentNullException(nameof(board), "Board cannot be null");
            if (board.particlePoolManager == null ||
                board.particlePoolManager.pools == null ||
                !board.particlePoolManager.pools.TryGetValue(particleType, out ObjectPool<Particle> pool))
            {
                throw new InvalidOperationException($"Missing particle pool for {particleType}");
            }

            Particle p = pool.Get();
            p.pool = pool;
            p.particleType = particleType;
            p.board = board;
            p.theRow = theRow;
            p.transform.SetParent(board.transform, false);
            p.transform.position = position;
            p.InitData();
            p.Play();
            if (!board.particles.Contains(p))
                board.particles.Add(p);
            return p;
        }
    }
}
