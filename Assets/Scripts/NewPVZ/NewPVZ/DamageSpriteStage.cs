using System;
using UnityEngine;

namespace NewPVZ
{
    [Serializable]
    public struct DamageSpriteStage
    {
        [Range(0f, 1f)]
        public float maxHealthRatio;
        public Sprite sprite;
        public Particle particle;
        [Tooltip("以 Visual 为基准的粒子位置")]
        public Vector2 particleOffset;
    }
}
