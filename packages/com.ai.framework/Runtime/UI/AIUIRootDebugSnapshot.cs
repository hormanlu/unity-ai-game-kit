namespace AI.Framework.UI
{
    public readonly struct AIUIRootDebugSnapshot
    {
        public AIUIRootDebugSnapshot(bool isLoaded, bool isPrefabBacked, string rootName, int layerCount, string rootAssetKey)
        {
            IsLoaded = isLoaded;
            IsPrefabBacked = isPrefabBacked;
            RootName = rootName;
            LayerCount = layerCount;
            RootAssetKey = rootAssetKey;
        }

        public bool IsLoaded { get; }

        public bool IsPrefabBacked { get; }

        public string RootName { get; }

        public int LayerCount { get; }

        public string RootAssetKey { get; }
    }
}
