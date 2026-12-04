using UnityEngine;

namespace NewPVZ
{
    public abstract class BulletHitEffect : ScriptableObject
    {
        public abstract void Apply(in BulletHitContext hit);
    }
}
