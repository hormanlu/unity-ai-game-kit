using System.Threading;
using UnityEngine;

namespace AI.Assets
{
    public readonly struct AIAssetLoadRequest<T>
        where T : Object
    {
        public AIAssetLoadRequest(string key, CancellationToken cancellationToken, AIAssetReleasePolicy releasePolicy = AIAssetReleasePolicy.ReleaseOnClose)
        {
            Key = key;
            CancellationToken = cancellationToken;
            ReleasePolicy = releasePolicy;
        }

        public string Key { get; }

        public CancellationToken CancellationToken { get; }

        public AIAssetReleasePolicy ReleasePolicy { get; }
    }
}
