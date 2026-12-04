using UnityEngine;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "BulletImpact", menuName = "配置文件/子弹命中/粒子和音效")]
    public sealed class BulletImpactEffect : BulletHitEffect
    {
        public ParticleType particleType;
        public SoundType soundType;
        [Range(0f, 1f)]
        public float volume = 0.5f;

        public override void Apply(in BulletHitContext hit)
        {
            ParticleManager.Instance?.CreateParticle(hit.Board, particleType, hit.Row, hit.Position);
            if (hit.ImpactArmor == null || !hit.ImpactArmor.ReplacesBulletHitSound)
                GameAPP.audioManager?.PlaySound(soundType, volume);
        }
    }
}
