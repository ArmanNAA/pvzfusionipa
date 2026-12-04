namespace NewPVZ
{
    public sealed class LoseMenu : BaseMenu
    {
        public TheButton restart;
        public TheButton mainMenu;

        internal void BindBoard(Board board)
        {
            if (board == null) return;
            if (restart != null && restart.onClick != null)
            {
                restart.onClick.RemoveAllListeners();
                restart.onClick.AddListener(board.RestartLevel);
            }
            if (mainMenu != null && mainMenu.onClick != null)
            {
                mainMenu.onClick.RemoveAllListeners();
                mainMenu.onClick.AddListener(() => board.LeaveLevel(false));
            }
        }
    }
}
