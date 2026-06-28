using System;

namespace AI.Assets
{
    public sealed class AIAssetLoadException : Exception
    {
        public AIAssetLoadException(string key, Type assetType, string message)
            : base($"Failed to load asset '{key}' as {assetType.FullName}: {message}")
        {
            Key = key;
            AssetType = assetType;
        }

        public string Key { get; }

        public Type AssetType { get; }
    }
}
