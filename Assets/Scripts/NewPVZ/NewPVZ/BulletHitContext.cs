using UnityEngine;

namespace NewPVZ
{
    public readonly struct BulletHitContext
    {
        public BulletEntity Bullet { get; }
        public GameEntity Target { get; }
        public Vector3 Position { get; }
        public float Damage { get; }
        internal ArmorComponent ImpactArmor { get; }

        public Board Board => Bullet != null ? Bullet.board : null;
        public int Row => Bullet != null ? Bullet.theRow : 0;

        public BulletHitContext(BulletEntity bullet, GameEntity target, Vector3 position, float damage)
        {
            Bullet = bullet;
            Target = target;
            Position = position;
            Damage = damage;
            ArmorComponent activeArmor = null;
            if (target != null)
            {
                if (target.TryGetEntityComponent(out SecondArmorComponent secondArmor) && secondArmor != null && secondArmor.Health > 0f)
                    activeArmor = secondArmor;
                else if (target.TryGetEntityComponent(out FirstArmorComponent firstArmor) && firstArmor != null && firstArmor.Health > 0f)
                    activeArmor = firstArmor;
            }
            ImpactArmor = activeArmor;
        }
    }
}
