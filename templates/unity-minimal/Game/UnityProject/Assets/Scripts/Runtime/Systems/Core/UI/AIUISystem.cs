using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AI.Assets;
using AI.Core.Subsystem;
using AI.Event.Subsystem;
using AI.Framework.GameplayTags;
using AI.Framework.UI;
using AI.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Scripting;
using UnityEngine.UI;

namespace AI.Runtime
{
    [Preserve]
    [AISubsystemDependency(typeof(AILogSystem))]
    [AISubsystemDependency(typeof(AISettingsSystem))]
    [AISubsystemDependency(typeof(AIResSystem))]
    [AISubsystemDependency(typeof(AIEventSystem))]
    [AISubsystemDependency(typeof(AIGameplayTagSystem))]
    [AISubsystem(priority: -60, phase: AISubsystemPhase.Runtime)]
    public sealed class AIUISystem : AIGameInstanceSubsystem
    {
        private readonly Dictionary<UILayerId, Transform> m_layerRoots = new Dictionary<UILayerId, Transform>();
        private AIResSystem m_resSystem;
        private IAIAssetProvider m_assets;
        private UIScreenRuntime m_runtime;
        private AIUISettings m_settings;
        private AIUIRoot m_uiRoot;
        private AIAssetHandle<GameObject> m_uiRootPrefabHandle;
        private GameObject m_uiRootInstance;
        private Task m_uiRootTask;
        private bool m_isRootPrefabBacked;

        public static AIUISystem Current => AISubsystemRuntime.GetSystem<AIUISystem>();

        public bool IsUIBootstrapped { get; private set; }

        public UIScreenRuntime Runtime => m_runtime;

        protected override void OnStart() => BootstrapUI();

        protected override void OnShutdown()
        {
            if (m_runtime != null)
            {
                m_runtime.CloseAllAsync().GetAwaiter().GetResult();
            }

            if (m_uiRootPrefabHandle.IsValid)
            {
                m_assets?.Release(m_uiRootPrefabHandle);
                m_uiRootPrefabHandle = default;
            }

            if (m_uiRootInstance != null)
            {
                UnityEngine.Object.Destroy(m_uiRootInstance);
                m_uiRootInstance = null;
            }

            m_layerRoots.Clear();
            m_runtime = null;
            m_uiRoot = null;
            m_uiRootTask = null;
            IsUIBootstrapped = false;
        }

        public void BootstrapUI()
        {
            if (IsUIBootstrapped)
            {
                return;
            }

            IsUIBootstrapped = true;
            m_settings = GetSubsystem<AISettingsSystem>()?.UISettings ?? new AIUISettings();
            m_resSystem = GetSubsystem<AIResSystem>();
            m_assets = m_resSystem?.AssetProvider;
            AIEventSystem eventSystem = GetSubsystem<AIEventSystem>();
            AIGameplayTagSystem tagSystem = GetSubsystem<AIGameplayTagSystem>();
            m_runtime = new UIScreenRuntime(m_assets, eventSystem?.Bus, tagSystem, ResolveLayerRoot);
            m_uiRootTask = LoadOrCreateUIRootAsync(CancellationToken.None);
            ObserveUIRootTask(m_uiRootTask);
            AILogSystem.Current?.Info("UI subsystem bootstrapped.");
        }

        public async Task BootstrapUIRootAsync(CancellationToken cancellationToken = default)
        {
            EnsureBootstrapped();
            m_uiRootTask ??= LoadOrCreateUIRootAsync(cancellationToken);
            await m_uiRootTask;
        }

        public async Task<UIScreenHandle> OpenAsync<TScreen>(UIScreenArgs args = null, CancellationToken cancellationToken = default)
            where TScreen : ScreenBase
        {
            EnsureBootstrapped();
            await BootstrapUIRootAsync(cancellationToken);
            return await m_runtime.OpenAsync<TScreen>(args ?? UIScreenArgs.Empty, cancellationToken);
        }

        public Task CloseAsync(UIScreenHandle handle)
        {
            EnsureBootstrapped();
            return m_runtime.CloseAsync(handle);
        }

        public Task CloseAllAsync()
        {
            EnsureBootstrapped();
            return m_runtime.CloseAllAsync();
        }

        public void RegisterScreen(UIScreenDescriptor descriptor)
        {
            EnsureBootstrapped();
            m_runtime.Register(descriptor);
        }

        public bool TryGetLayerRoot(UILayerId layer, out Transform root)
        {
            EnsureBootstrapped();
            try
            {
                root = ResolveLayerRoot(layer);
                return root != null;
            }
            catch (InvalidOperationException)
            {
                root = null;
                return false;
            }
        }

        public UIScreenDebugSnapshot GetDebugSnapshot()
        {
            EnsureBootstrapped();
            return m_runtime.GetDebugSnapshot();
        }

        public AIUIRootDebugSnapshot GetRootDebugSnapshot()
        {
            EnsureBootstrapped();
            return m_uiRoot != null
                ? m_uiRoot.GetDebugSnapshot(m_isRootPrefabBacked, GetRootAssetKey())
                : new AIUIRootDebugSnapshot(false, false, null, 0, GetRootAssetKey());
        }

        private void EnsureBootstrapped()
        {
            if (!IsUIBootstrapped || m_runtime == null)
            {
                BootstrapUI();
            }
        }

        private async Task LoadOrCreateUIRootAsync(CancellationToken cancellationToken)
        {
            if (m_uiRoot != null)
            {
                return;
            }

            if (ShouldLoadRootPrefab() && m_assets != null)
            {
                try
                {
                    string rootAssetKey = GetRootAssetKey();
                    m_uiRootPrefabHandle = await m_assets.LoadAsync<GameObject>(rootAssetKey, cancellationToken);
                    m_uiRootInstance = UnityEngine.Object.Instantiate(m_uiRootPrefabHandle.Asset);
                    m_uiRootInstance.name = "UIRoot";
                    m_uiRoot = m_uiRootInstance.GetComponent<AIUIRoot>();
                    if (m_uiRoot == null)
                    {
                        throw new InvalidOperationException($"UIRoot prefab '{rootAssetKey}' is missing {nameof(AIUIRoot)}.");
                    }

                    EnsureRuntimeEventSystem(m_uiRootInstance.transform);
                    m_isRootPrefabBacked = true;
                }
                catch (Exception exception) when (!(exception is OperationCanceledException))
                {
                    AILogSystem.Current?.Warning($"Failed to load UIRoot prefab '{GetRootAssetKey()}'. Falling back to generated UIRoot. {exception.Message}");
                    ReleaseRootPrefabHandle();
                }
            }

            if (m_uiRoot == null)
            {
                CreateGeneratedUIRoot();
            }

            UnityEngine.Object.DontDestroyOnLoad(m_uiRootInstance);
            m_uiRoot.RebuildLayerCache();
            CacheLayerRootsFromRoot();
        }

        private void CreateGeneratedUIRoot()
        {
            m_uiRootInstance = new GameObject("UIRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(AIUIRoot));
            Canvas rootCanvas = m_uiRootInstance.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 0;
            CanvasScaler scaler = m_uiRootInstance.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform safeAreaRoot = CreateStretchRect("SafeAreaRoot", m_uiRootInstance.transform);
            var bindings = new[]
            {
                CreateLayerBinding(UILayerId.Static, 0, safeAreaRoot),
                CreateLayerBinding(UILayerId.Hud, 100, safeAreaRoot),
                CreateLayerBinding(UILayerId.Screen, 200, safeAreaRoot),
                CreateLayerBinding(UILayerId.Popup, 300, safeAreaRoot),
                CreateLayerBinding(UILayerId.Overlay, 400, safeAreaRoot),
                CreateLayerBinding(UILayerId.Floating, 500, safeAreaRoot),
            };

            EnsureRuntimeEventSystem(m_uiRootInstance.transform);
            m_uiRoot = m_uiRootInstance.GetComponent<AIUIRoot>();
            m_uiRoot.Configure(null, safeAreaRoot, bindings);
            m_isRootPrefabBacked = false;
        }

        private static AIUIRootLayerBinding CreateLayerBinding(UILayerId layer, int sortingOrder, Transform parent)
        {
            RectTransform layerRoot = CreateStretchRect($"Canvas_{layer}", parent);
            Canvas canvas = layerRoot.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            layerRoot.gameObject.AddComponent<GraphicRaycaster>();
            return new AIUIRootLayerBinding(layer, layerRoot);
        }

        private static RectTransform CreateStretchRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;
            return rect;
        }

        private static void EnsureRuntimeEventSystem(Transform parent)
        {
            EventSystem eventSystem = UnityEngine.Object.FindObjectOfType<EventSystem>();
            if (eventSystem == null)
            {
                var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                eventSystemObject.transform.SetParent(parent, false);
                return;
            }

            if (eventSystem.GetComponent<BaseInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<StandaloneInputModule>();
            }
        }

        private Transform ResolveLayerRoot(UILayerId layer)
        {
            if (m_layerRoots.TryGetValue(layer, out Transform root) && root != null)
            {
                return root;
            }

            if (m_uiRoot != null && m_uiRoot.TryGetLayerRoot(layer, out root) && root != null)
            {
                m_layerRoots[layer] = root;
                return root;
            }

            throw new InvalidOperationException($"UIRoot is missing layer root binding for {layer}.");
        }

        private void CacheLayerRootsFromRoot()
        {
            m_layerRoots.Clear();
            CacheLayerRootOrThrow(UILayerId.Static);
            CacheLayerRootOrThrow(UILayerId.Hud);
            CacheLayerRootOrThrow(UILayerId.Screen);
            CacheLayerRootOrThrow(UILayerId.Popup);
            CacheLayerRootOrThrow(UILayerId.Overlay);
            CacheLayerRootOrThrow(UILayerId.Floating);
        }

        private void CacheLayerRootOrThrow(UILayerId layer)
        {
            if (m_uiRoot.TryGetLayerRoot(layer, out Transform root) && root != null)
            {
                m_layerRoots[layer] = root;
                return;
            }

            throw new InvalidOperationException($"UIRoot is missing layer binding for {layer}.");
        }

        private bool ShouldLoadRootPrefab() => m_settings == null || (m_settings.LoadUIRootPrefab && !string.IsNullOrWhiteSpace(GetRootAssetKey()));

        private string GetRootAssetKey() => m_settings != null && !string.IsNullOrWhiteSpace(m_settings.UIRootAssetKey) ? m_settings.UIRootAssetKey.Trim() : "UIRoot";

        private void ReleaseRootPrefabHandle()
        {
            if (m_uiRootPrefabHandle.IsValid)
            {
                m_assets?.Release(m_uiRootPrefabHandle);
                m_uiRootPrefabHandle = default;
            }
        }

        private async void ObserveUIRootTask(Task task)
        {
            try
            {
                await task;
            }
            catch (Exception exception)
            {
                AILogSystem.Current?.Error($"UIRoot bootstrap failed. {exception.Message}");
            }
        }
    }
}
