using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "SoundData", menuName = "配置文件/音频数据")]
    public class SoundDataAsset : ScriptableObject
    {
        public List<AudioClip> clips = new List<AudioClip>();
        public SoundType soundType;
        [Header("开始时间")]
        public float startTime;
        [Header("音调")]
        public bool randomPitch;
        public float minPitch = 1f;
        public float maxPitch = 1f;
    }
}
