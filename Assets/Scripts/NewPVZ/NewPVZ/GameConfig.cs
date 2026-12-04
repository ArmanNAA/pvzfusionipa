using UnityEngine.Scripting;

namespace NewPVZ
{
    [Preserve]
    public class GameConfig
    {
        [JsonProperty("gameSpeed")]
        public int GameSpeed = 1;
        internal int gameSpeed { get => GameSpeed; set => GameSpeed = value; }
        public float musicVolume = 1f;
        public float soundVolume = 1f;
        public int difficulty = 0;

        public GameConfig()
        {
        }
    }
}
