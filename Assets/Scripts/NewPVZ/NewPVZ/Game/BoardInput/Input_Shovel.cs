namespace NewPVZ.Game.BoardInput
{
    public class Input_Shovel : Input_Tool
    {
        protected override string HeldIconName => "鼠标铲子";
        public override InputType InputType => InputType.Shovel;

        protected override void UseOn(BoardInput boardInput, PlantEntity plant)
        {
            if (plant != null)
            {
                plant.Die();
                GameAPP.audioManager?.PlaySound(SoundType.ShovelPlant, 0.5f);
            }
            boardInput?.ChangeInputType(InputType.None);
        }
    }
}
