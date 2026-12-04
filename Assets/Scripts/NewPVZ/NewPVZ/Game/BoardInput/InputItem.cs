namespace NewPVZ.Game.BoardInput
{
    public abstract class InputItem
    {
        public abstract InputType InputType { get; }
        public virtual bool Check(object obj) => true;
        public abstract void OnEnter(object obj);
        public abstract void OnExit();
        public virtual void OnUpdate() { }
        public virtual void MouseLeftDown(BoardInput boardInput) { }
        public virtual void MouseRightDown(BoardInput boardInput) => boardInput?.ChangeInputType(InputType.None);
    }
}
