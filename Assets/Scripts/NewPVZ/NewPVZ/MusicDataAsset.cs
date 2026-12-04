using UnityEngine;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "MusicData", menuName = "配置文件/音乐数据")]
    public class MusicDataAsset : ScriptableObject
    {
        public MusicType musicType;
        public AudioClip preMusic;
        public AudioClip musicClip;
        public AudioClip musicClip_drum;
        public float startTime;
    }
}
