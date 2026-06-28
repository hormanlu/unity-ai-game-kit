using System;

namespace AI.Framework.UI
{
    public readonly struct UIScreenOpeningEvent
    {
        public UIScreenOpeningEvent(UIScreenHandle handle, Type screenType, string assetKey)
        {
            Handle = handle;
            ScreenType = screenType;
            AssetKey = assetKey;
        }

        public UIScreenHandle Handle { get; }

        public Type ScreenType { get; }

        public string AssetKey { get; }
    }

    public readonly struct UIScreenOpenedEvent
    {
        public UIScreenOpenedEvent(UIScreenHandle handle, Type screenType, string assetKey)
        {
            Handle = handle;
            ScreenType = screenType;
            AssetKey = assetKey;
        }

        public UIScreenHandle Handle { get; }

        public Type ScreenType { get; }

        public string AssetKey { get; }
    }

    public readonly struct UIScreenClosingEvent
    {
        public UIScreenClosingEvent(UIScreenHandle handle, Type screenType, string assetKey)
        {
            Handle = handle;
            ScreenType = screenType;
            AssetKey = assetKey;
        }

        public UIScreenHandle Handle { get; }

        public Type ScreenType { get; }

        public string AssetKey { get; }
    }

    public readonly struct UIScreenClosedEvent
    {
        public UIScreenClosedEvent(UIScreenHandle handle, Type screenType, string assetKey)
        {
            Handle = handle;
            ScreenType = screenType;
            AssetKey = assetKey;
        }

        public UIScreenHandle Handle { get; }

        public Type ScreenType { get; }

        public string AssetKey { get; }
    }
}
