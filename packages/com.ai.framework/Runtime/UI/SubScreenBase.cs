namespace AI.Framework.UI
{
    public abstract class SubScreenBase<TPanel> : ScreenBase<TPanel>
        where TPanel : PanelBase
    {
        internal void SetParentScreen(ScreenBase parent)
        {
            ParentScreen = parent;
        }

        public ScreenBase ParentScreen { get; private set; }
    }
}
