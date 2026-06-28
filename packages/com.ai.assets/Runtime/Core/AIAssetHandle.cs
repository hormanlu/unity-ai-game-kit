using UnityEngine;

namespace AI.Assets
{
    public readonly struct AIAssetHandle<T>
        where T : Object
    {
        internal AIAssetHandle(string key, T asset, object releaseToken, AIAssetReleasePolicy releasePolicy)
        {
            Key = key;
            Asset = asset;
            ReleaseToken = releaseToken;
            ReleasePolicy = releasePolicy;
        }

        public string Key { get; }

        public T Asset { get; }

        public AIAssetReleasePolicy ReleasePolicy { get; }

        public bool IsValid => Asset != null && ReleaseToken != null;

        internal object ReleaseToken { get; }
    }
}
