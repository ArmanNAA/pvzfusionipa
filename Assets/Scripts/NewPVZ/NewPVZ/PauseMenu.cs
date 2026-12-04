using UnityEngine;
using UnityEngine.UI;

namespace NewPVZ
{
    public class PauseMenu : BaseMenu
    {
        public Board board;
        public TheButton lookAlmanac;
        public TheButton option;
        public TheButton restart;
        public TheButton mainMenu;
        public TheButton backToGame;
        public Slider slider_sound;
        public Slider slider_music;
        public Slider slider_difficulty;
        private int openedFrame;

        public void ShowAsMainMenu()
        {
            board = null;
            if (lookAlmanac != null) lookAlmanac.gameObject.SetActive(false);
            if (option != null) option.gameObject.SetActive(false);
            if (restart != null) restart.gameObject.SetActive(false);
            if (mainMenu != null) mainMenu.gameObject.SetActive(false);
        }

        public override void BindingButtons()
        {
            lookAlmanac?.onClick?.AddListener(() => GameAPP.UIManager?.Push(MenuType.AlmanacMenu));
            backToGame?.onClick?.AddListener(ResumeGame);
            mainMenu?.onClick?.AddListener(() => ConfirmLevelExit(false));
            restart?.onClick?.AddListener(() => ConfirmLevelExit(true));

            if (GameAPP.config != null)
            {
                if (slider_sound != null) slider_sound.value = GameAPP.config.soundVolume;
                if (slider_music != null) slider_music.value = GameAPP.config.musicVolume;
                if (slider_difficulty != null) slider_difficulty.value = GameAPP.config.difficulty;
            }
        }

        public override void OnEnter()
        {
            openedFrame = Time.frameCount;
            Board activeBoard = Board.Instance;
            if (board == null && activeBoard != null && activeBoard.theStatus == BoardStatus.Pause)
                BindBoard(activeBoard);
        }

        internal void BindBoard(Board value)
        {
            board = value;
        }

        private void ResumeGame()
        {
            if (board != null && board.theStatus == BoardStatus.Pause)
                board.UnPause();
            else
                Pop();
        }

        private void ConfirmLevelExit(bool restartLevel)
        {
            Board pausedBoard = board;
            if (pausedBoard == null || pausedBoard.theStatus != BoardStatus.Pause) return;

            SecondCheckMenu.Show(restartLevel ? "你真的要重新开始吗" : "中途退出不会保存关卡进度", () =>
            {
                if (pausedBoard == null || pausedBoard != board || pausedBoard.theStatus != BoardStatus.Pause) return;
                if (restartLevel)
                    pausedBoard.RestartLevel();
                else
                    pausedBoard.LeaveLevel(false);
            });
        }

        private void LateUpdate()
        {
            if (!Interactable) return;

            if (GameAPP.config != null)
            {
                if (slider_sound != null) GameAPP.config.soundVolume = slider_sound.value;
                if (slider_music != null) GameAPP.config.musicVolume = slider_music.value;
                if (slider_difficulty != null) GameAPP.config.difficulty = Mathf.RoundToInt(slider_difficulty.value);
            }

            if (board != null && Time.frameCount != openedFrame &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)))
                ResumeGame();
        }
    }
}
