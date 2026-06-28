using System.Threading;
using System.Threading.Tasks;
using AI.Assets;
using AI.Assets.Addressables;
using AI.Core.Subsystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

namespace AI.Runtime
{
    [Preserve]
    [AISubsystemDependency(typeof(AILogSystem))]
    [AISubsystem(priority: -90, phase: AISubsystemPhase.Core)]
    public sealed class AIResSystem : AIGameInstanceSubsystem
    {
        private AddressablesAssetProvider m_addressablesProvider;

        public IAIAssetProvider AssetProvider => m_addressablesProvider;

        protected override void OnInitialize()
        {
            m_addressablesProvider = new AddressablesAssetProvider();
            AILogSystem.Current?.Info("Resource subsystem initialized with Addressables provider.");
        }

        protected override void OnShutdown()
        {
            m_addressablesProvider?.Clear();
            m_addressablesProvider = null;
        }

        public Task InitializeAssetsAsync(CancellationToken cancellationToken = default) => m_addressablesProvider.InitializeAsync(cancellationToken);

        public Task<AIAssetHandle<T>> LoadAsync<T>(string key, CancellationToken cancellationToken = default) where T : Object => m_addressablesProvider.LoadAsync<T>(key, cancellationToken);

        public Task<bool> ExistsAsync<T>(string key, CancellationToken cancellationToken = default) where T : Object => m_addressablesProvider.ExistsAsync<T>(key, cancellationToken);

        public Task<AIAssetSceneHandle> LoadSceneAsync(string key, LoadSceneMode mode, CancellationToken cancellationToken = default) => m_addressablesProvider.LoadSceneAsync(key, mode, cancellationToken);

        public Task UnloadSceneAsync(AIAssetSceneHandle handle, CancellationToken cancellationToken = default) => m_addressablesProvider.UnloadSceneAsync(handle, cancellationToken);

        public void Release<T>(AIAssetHandle<T> handle) where T : Object => m_addressablesProvider.Release(handle);
    }
}
