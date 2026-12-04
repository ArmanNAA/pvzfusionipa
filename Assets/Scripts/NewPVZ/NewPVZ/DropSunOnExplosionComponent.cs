using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class DropSunOnExplosionComponent : EntityComponent
    {
        [Min(1)]
        public int sunCount = 1;
        [Min(1)]
        public int sunValue = 25;

        public override string Name => "爆炸掉落阳光组件";

        public override void InitComponent()
        {
            if (Entity != null && Entity.TryGetEntityComponent(out ExplosionComponent explosion) && explosion != null)
                explosion.Exploded += DropSuns;
        }

        private void DropSuns(Vector3 center)
        {
            if (Entity == null || ParticleManager.Instance == null) return;
            Camera cam = Entity.board != null ? Entity.board.boardCamera : null;
            for (int i = 0; i < sunCount; i++)
            {
                Particle p = ParticleManager.Instance.CreateParticle(Entity.board, ParticleType.Sun, Entity.theRow, center);
                if (p is Sun sun)
                    sun.BeginThrow(sunValue, cam);
            }
        }
    }
}
