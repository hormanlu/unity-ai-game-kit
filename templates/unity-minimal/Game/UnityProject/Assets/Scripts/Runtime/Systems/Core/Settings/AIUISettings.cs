using System;

namespace AI.Runtime
{
    [Serializable]
    public sealed class AIUISettings
    {
        public bool LoadUIRootPrefab { get; set; } = true;

        public string UIRootAssetKey { get; set; } = "UIRoot";

        public bool OpenDefaultScreenOnBootstrap { get; set; }

        public string DefaultBootstrapScreenAssetKey { get; set; } = string.Empty;
    }
}
