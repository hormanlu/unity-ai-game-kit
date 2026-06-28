using System;
using AI.UI;

namespace AI.Framework.UI
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class UIScreenAttribute : Attribute
    {
        public UIScreenAttribute(string assetKey)
        {
            AssetKey = assetKey;
        }

        public string AssetKey { get; }

        public UILayerId Layer { get; set; } = UILayerId.Screen;

        public UICacheMode CacheMode { get; set; } = UICacheMode.DestroyOnClose;

        public UIScreenMode ScreenMode { get; set; } = UIScreenMode.Stack;

        public bool AllowMultiple { get; set; }

        public int DefaultSortingOrder { get; set; }

        public string Tags { get; set; }
    }
}
