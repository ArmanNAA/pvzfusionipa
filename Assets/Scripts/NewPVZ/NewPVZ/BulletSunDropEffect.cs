using UnityEngine;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "BulletSunDrop", menuName = "配置文件/子弹命中/掉落阳光")]
    public sealed class BulletSunDropEffect : BulletHitEffect
    {
        [Min(1)]
        public int value = 10;

        public override void Apply(in BulletHitContext hit)
        {
            if (hit.Target is not ZombieEntity) return;
            Particle particle = ParticleManager.Instance?.CreateParticle(hit.Board, ParticleType.LittleSun, hit.Row, hit.Position);
            if (particle is Sun sun)
                sun.BeginThrow(value, hit.Board != null ? hit.Board.boardCamera : null);
        }
    }
}
