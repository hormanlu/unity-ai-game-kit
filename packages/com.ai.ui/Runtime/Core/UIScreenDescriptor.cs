using System;

namespace AI.UI
{
    public readonly struct UIScreenDescriptor
    {
        public UIScreenDescriptor(
            Type screenType,
            Type panelType,
            string assetKey,
            UILayerId layer,
            UICacheMode cacheMode,
            UIScreenMode screenMode,
            bool allowMultiple,
            int defaultSortingOrder,
            string[] tags)
        {
            ScreenType = screenType;
            PanelType = panelType;
            AssetKey = assetKey;
            Layer = layer;
            CacheMode = cacheMode;
            ScreenMode = screenMode;
            AllowMultiple = allowMultiple;
            DefaultSortingOrder = defaultSortingOrder;
            Tags = tags ?? Array.Empty<string>();
        }

        public Type ScreenType { get; }

        public Type PanelType { get; }

        public string AssetKey { get; }

        public UILayerId Layer { get; }

        public UICacheMode CacheMode { get; }

        public UIScreenMode ScreenMode { get; }

        public bool AllowMultiple { get; }

        public int DefaultSortingOrder { get; }

        public string[] Tags { get; }

        public bool IsValid => ScreenType != null && PanelType != null && !string.IsNullOrWhiteSpace(AssetKey);
    }
}
