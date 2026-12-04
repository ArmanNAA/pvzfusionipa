using System;
using UnityEngine;

namespace RhythmGame
{
    [Serializable]
    public class PlayerSettings
    {
        public KeyCode k1;
        public KeyCode k2;
        public KeyCode k3;
        public KeyCode k4;
        public int clickDelayMs;

        // The source applies positive values as a delay before judging a press.
        internal float ClickDelaySeconds => Mathf.Max(0, clickDelayMs) * 0.001f;

        internal KeyCode GetLaneKey(int lane, KeyCode prefabKey)
        {
            KeyCode configured = lane switch
            {
                0 => k1,
                1 => k2,
                2 => k3,
                3 => k4,
                _ => KeyCode.None,
            };
            return configured == KeyCode.None ? prefabKey : configured;
        }
    }
}
