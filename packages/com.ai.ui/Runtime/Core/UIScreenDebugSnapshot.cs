namespace AI.UI
{
    public readonly struct UIScreenDebugSnapshot
    {
        public UIScreenDebugSnapshot(int registryCount, int activeScreenCount, int screenStackCount, int popupStackCount)
        {
            RegistryCount = registryCount;
            ActiveScreenCount = activeScreenCount;
            ScreenStackCount = screenStackCount;
            PopupStackCount = popupStackCount;
        }

        public int RegistryCount { get; }

        public int ActiveScreenCount { get; }

        public int ScreenStackCount { get; }

        public int PopupStackCount { get; }
    }
}
