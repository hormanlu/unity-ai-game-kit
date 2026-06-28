# AI 资源加载

`com.ai.assets` 是原子资源加载 package。它暴露异步加载和释放契约，并把 Addressables 细节封装在 `IAIAssetProvider` 后面。

P0 范围：

- `IAIAssetProvider`
- `AIAssetHandle<T>`
- `AIAssetReleasePolicy`
- `AddressablesAssetProvider`
