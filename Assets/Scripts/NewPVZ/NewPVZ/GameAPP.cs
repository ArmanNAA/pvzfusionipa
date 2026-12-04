using NewPVZ.GameLevel;
using UnityEngine;

namespace NewPVZ
{
    public class GameAPP : MonoBehaviour
    {
        public static GameConfig config;
        public static UIManager UIManager;
        public static CursorManager cursorManager;
        public static LevelManager levelManager;
        public static AudioManager audioManager;
        public static bool developMode;

        private void Awake()
        {
            InitManagers();
        }

        private void InitManagers()
        {
            UIManager = new UIManager();
            cursorManager = new CursorManager();
            levelManager = new LevelManager();
            config = levelManager.Progress.Config;
            audioManager = new AudioManager();
        }

        private void Start()
        {
            UIManager.Push(MenuType.MainMenu);
            if (config != null)
                Time.timeScale = Mathf.Max(1, config.GameSpeed);
        }

        private void Update()
        {
            audioManager?.UpdateMusic();
            if (Input.GetKeyDown(KeyCode.F9))
                developMode = !developMode;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveStateOnBackground();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) SaveStateOnBackground();
        }

        private static void SaveStateOnBackground()
        {
            levelManager?.Progress?.SaveNow();
        }
    }
}
