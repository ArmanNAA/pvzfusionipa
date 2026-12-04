namespace NewPVZ.Game.BoardInput
{
    public class Input_None : InputItem
    {
        public override InputType InputType => InputType.None;
        public override void OnEnter(object obj) { }
        public override void OnExit() { }
    }
}
