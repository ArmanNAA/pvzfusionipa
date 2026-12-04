namespace NewPVZ.Game.BoardInput
{
    public sealed class Input_Fertilizer : Input_Tool
    {
        protected override string HeldIconName => "鼠标肥料";
        public override InputType InputType => InputType.Fertilizer;

        protected override bool CanTarget(PlantEntity plant)
        {
            return Tool is Fertilizer fert && fert.CanFertilize(plant);
        }

        protected override void UseOn(BoardInput boardInput, PlantEntity plant)
        {
            if (Tool is Fertilizer fert && fert.CanPick() && fert.CanFertilize(plant))
                fert.Use(plant);
            boardInput?.ChangeInputType(InputType.None);
        }
    }
}
