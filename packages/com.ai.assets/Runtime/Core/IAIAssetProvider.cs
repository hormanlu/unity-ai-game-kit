using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AI.Assets
{
    public interface IAIAssetProvider
    {
        Task<bool> ExistsAsync<T>(string key, CancellationToken cancellationToken)
            where T : Object;

        Task<AIAssetHandle<T>> LoadAsync<T>(string key, CancellationToken cancellationToken)
            where T : Object;

        Task<AIAssetSceneHandle> LoadSceneAsync(string key, LoadSceneMode mode, CancellationToken cancellationToken);

        Task UnloadSceneAsync(AIAssetSceneHandle handle, CancellationToken cancellationToken);

        void Release<T>(AIAssetHandle<T> handle)
            where T : Object;
    }
}
