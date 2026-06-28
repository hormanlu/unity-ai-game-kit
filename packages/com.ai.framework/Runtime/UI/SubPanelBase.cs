namespace AI.Framework.UI
{
    public abstract class SubPanelBase : PanelBase
    {
        internal void SetParentScreen(ScreenBase parent)
        {
            ParentScreen = parent;
        }

        public ScreenBase ParentScreen { get; private set; }
    }
}
