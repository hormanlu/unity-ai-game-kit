using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityAddressables = UnityEngine.AddressableAssets.Addressables;
using UnityAddressableResourceLocator = UnityEngine.AddressableAssets.ResourceLocators.IResourceLocator;

namespace AI.Assets.Addressables
{
    public sealed class AddressablesAssetProvider : IAIAssetProvider
    {
        private readonly Dictionary<CacheKey, CachedAsset> m_cache = new Dictionary<CacheKey, CachedAsset>();
        private readonly List<AsyncOperationHandle<SceneInstance>> m_sceneOperations = new List<AsyncOperationHandle<SceneInstance>>();
        private Task m_initializeTask;
        private AsyncOperationHandle<UnityAddressableResourceLocator> m_initializeOperation;
        private bool m_hasInitializeOperation;

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (m_initializeTask == null || m_initializeTask.IsFaulted || m_initializeTask.IsCanceled)
            {
                m_initializeTask = InitializeInternalAsync();
            }

            await m_initializeTask;
            cancellationToken.ThrowIfCancellationRequested();
        }

        public async Task<AIAssetHandle<T>> LoadAsync<T>(string key, CancellationToken cancellationToken)
            where T : UnityEngine.Object
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new AIAssetLoadException(key, typeof(T), "Asset key is empty.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            await InitializeAsync(cancellationToken);

            CacheKey cacheKey = new CacheKey(key, typeof(T));
            if (m_cache.TryGetValue(cacheKey, out CachedAsset cached) && cached.Asset != null)
            {
                cached.RefCount++;
                return new AIAssetHandle<T>(key, (T)cached.Asset, new ReleaseToken(cacheKey), AIAssetReleasePolicy.ReleaseOnClose);
            }

            AsyncOperationHandle<T> operation = UnityAddressables.LoadAssetAsync<T>(key);
            try
            {
                T asset = await operation.Task;
                cancellationToken.ThrowIfCancellationRequested();

                if (operation.Status != AsyncOperationStatus.Succeeded || asset == null)
                {
                    string error = operation.OperationException != null ? operation.OperationException.Message : operation.Status.ToString();
                    UnityAddressables.Release(operation);
                    throw new AIAssetLoadException(key, typeof(T), error);
                }

                m_cache[cacheKey] = new CachedAsset(operation, asset, 1);
                return new AIAssetHandle<T>(key, asset, new ReleaseToken(cacheKey), AIAssetReleasePolicy.ReleaseOnClose);
            }
            catch (OperationCanceledException)
            {
                if (operation.IsValid())
                {
                    UnityAddressables.Release(operation);
                }

                throw;
            }
            catch (AIAssetLoadException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (operation.IsValid())
                {
                    UnityAddressables.Release(operation);
                }

                throw new AIAssetLoadException(key, typeof(T), ex.Message);
            }
        }

        public async Task<bool> ExistsAsync<T>(string key, CancellationToken cancellationToken)
            where T : UnityEngine.Object
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            cancellationToken.ThrowIfCancellationRequested();
            await InitializeAsync(cancellationToken);

            AsyncOperationHandle<IList<IResourceLocation>> operation = UnityAddressables.LoadResourceLocationsAsync(key, typeof(T));
            try
            {
                IList<IResourceLocation> locations = await operation.Task;
                cancellationToken.ThrowIfCancellationRequested();
                return operation.Status == AsyncOperationStatus.Succeeded && locations != null && locations.Count > 0;
            }
            finally
            {
                if (operation.IsValid())
                {
                    UnityAddressables.Release(operation);
                }
            }
        }

        public async Task<AIAssetSceneHandle> LoadSceneAsync(string key, LoadSceneMode mode, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new AIAssetLoadException(key, typeof(SceneInstance), "Scene key is empty.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            await InitializeAsync(cancellationToken);

            AsyncOperationHandle<SceneInstance> operation = UnityAddressables.LoadSceneAsync(key, mode);
            try
            {
                await operation.Task;
                cancellationToken.ThrowIfCancellationRequested();

                if (operation.Status != AsyncOperationStatus.Succeeded)
                {
                    string error = operation.OperationException != null ? operation.OperationException.Message : operation.Status.ToString();
                    if (operation.IsValid())
                    {
                        UnityAddressables.Release(operation);
                    }

                    throw new AIAssetLoadException(key, typeof(SceneInstance), error);
                }

                m_sceneOperations.Add(operation);
                return new AIAssetSceneHandle(key, new SceneReleaseToken(operation));
            }
            catch (OperationCanceledException)
            {
                if (operation.IsValid())
                {
                    UnityAddressables.Release(operation);
                }

                throw;
            }
            catch (AIAssetLoadException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (operation.IsValid())
                {
                    UnityAddressables.Release(operation);
                }

                throw new AIAssetLoadException(key, typeof(SceneInstance), ex.Message);
            }
        }

        public async Task UnloadSceneAsync(AIAssetSceneHandle handle, CancellationToken cancellationToken)
        {
            if (!handle.IsValid || !(handle.ReleaseToken is SceneReleaseToken token))
            {
                return;
            }

            cancellationToken.ThrowIfCancellationRequested();
            AsyncOperationHandle<SceneInstance> operation = token.Operation;
            if (!operation.IsValid())
            {
                return;
            }

            AsyncOperationHandle<SceneInstance> unloadOperation = UnityAddressables.UnloadSceneAsync(operation);
            await unloadOperation.Task;
            cancellationToken.ThrowIfCancellationRequested();
            m_sceneOperations.Remove(operation);
        }

        private async Task InitializeInternalAsync()
        {
            m_initializeOperation = UnityAddressables.InitializeAsync(false);
            m_hasInitializeOperation = true;
            try
            {
                await m_initializeOperation.Task;
                if (m_initializeOperation.Status != AsyncOperationStatus.Succeeded)
                {
                    string error = m_initializeOperation.OperationException != null
                        ? m_initializeOperation.OperationException.Message
                        : m_initializeOperation.Status.ToString();
                    throw new AIAssetLoadException("Addressables.Initialize", typeof(UnityAddressableResourceLocator), error);
                }
            }
            catch (AIAssetLoadException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new AIAssetLoadException("Addressables.Initialize", typeof(UnityAddressableResourceLocator), ex.Message);
            }
        }

        public void Release<T>(AIAssetHandle<T> handle)
            where T : UnityEngine.Object
        {
            if (!handle.IsValid || !(handle.ReleaseToken is ReleaseToken token))
            {
                return;
            }

            if (!m_cache.TryGetValue(token.Key, out CachedAsset cached))
            {
                return;
            }

            cached.RefCount--;
            if (cached.RefCount > 0)
            {
                return;
            }

            if (cached.Operation.IsValid())
            {
                UnityAddressables.Release(cached.Operation);
            }

            m_cache.Remove(token.Key);
        }

        public void Clear()
        {
            foreach (CachedAsset cached in m_cache.Values)
            {
                if (cached.Operation.IsValid())
                {
                    UnityAddressables.Release(cached.Operation);
                }
            }

            m_cache.Clear();
            for (int i = m_sceneOperations.Count - 1; i >= 0; i--)
            {
                AsyncOperationHandle<SceneInstance> operation = m_sceneOperations[i];
                if (operation.IsValid())
                {
                    UnityAddressables.Release(operation);
                }
            }

            m_sceneOperations.Clear();
            if (m_hasInitializeOperation && m_initializeOperation.IsValid())
            {
                UnityAddressables.Release(m_initializeOperation);
            }

            m_hasInitializeOperation = false;
            m_initializeTask = null;
        }

        private readonly struct CacheKey : IEquatable<CacheKey>
        {
            public CacheKey(string key, Type assetType)
            {
                Key = key;
                AssetType = assetType;
            }

            public string Key { get; }

            public Type AssetType { get; }

            public bool Equals(CacheKey other)
            {
                return string.Equals(Key, other.Key, StringComparison.Ordinal) && AssetType == other.AssetType;
            }

            public override bool Equals(object obj)
            {
                return obj is CacheKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((Key != null ? Key.GetHashCode() : 0) * 397) ^ (AssetType != null ? AssetType.GetHashCode() : 0);
                }
            }
        }

        private sealed class CachedAsset
        {
            public CachedAsset(AsyncOperationHandle operation, UnityEngine.Object asset, int refCount)
            {
                Operation = operation;
                Asset = asset;
                RefCount = refCount;
            }

            public AsyncOperationHandle Operation { get; }

            public UnityEngine.Object Asset { get; }

            public int RefCount { get; set; }
        }

        private sealed class ReleaseToken
        {
            public ReleaseToken(CacheKey key)
            {
                Key = key;
            }

            public CacheKey Key { get; }
        }

        private sealed class SceneReleaseToken
        {
            public SceneReleaseToken(AsyncOperationHandle<SceneInstance> operation)
            {
                Operation = operation;
            }

            public AsyncOperationHandle<SceneInstance> Operation { get; }
        }
    }
}
