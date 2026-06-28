using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AI.Assets;
using AI.Event;
using AI.Framework.GameplayTags;
using AI.UI;
using UnityEngine;

namespace AI.Framework.UI
{
    public sealed class UIScreenRuntime
    {
        private readonly IAIAssetProvider m_assets;
        private readonly IAIEventBus m_events;
        private readonly AIGameplayTagSystem m_tags;
        private readonly Func<UILayerId, Transform> m_layerResolver;
        private readonly IUIScreenFactory m_factory;
        private readonly UIScreenRegistryData m_registry = new UIScreenRegistryData();
        private readonly UIStackModel m_stack = new UIStackModel();
        private readonly Dictionary<int, ScreenBase> m_activeScreens = new Dictionary<int, ScreenBase>();
        private readonly Dictionary<Type, UIScreenHandle> m_singletonHandles = new Dictionary<Type, UIScreenHandle>();
        private int m_nextHandleId;

        public UIScreenRuntime(
            IAIAssetProvider assets,
            IAIEventBus events,
            AIGameplayTagSystem tags,
            Func<UILayerId, Transform> layerResolver,
            IUIScreenFactory factory = null)
        {
            m_assets = assets ?? throw new ArgumentNullException(nameof(assets));
            m_events = events;
            m_tags = tags;
            m_layerResolver = layerResolver ?? throw new ArgumentNullException(nameof(layerResolver));
            m_factory = factory ?? new ReflectionUIScreenFactory();
        }

        public UIScreenRegistryData Registry => m_registry;

        public void Register(UIScreenDescriptor descriptor)
        {
            if (!m_registry.Register(descriptor))
            {
                throw new ArgumentException("Invalid UI screen descriptor.", nameof(descriptor));
            }
        }

        public async Task<UIScreenHandle> OpenAsync<TScreen>(UIScreenArgs args = null, CancellationToken cancellationToken = default)
            where TScreen : ScreenBase
        {
            Type screenType = typeof(TScreen);
            if (!m_registry.TryGet(screenType, out UIScreenDescriptor descriptor))
            {
                throw new InvalidOperationException($"UI screen {screenType.FullName} is not registered. Run AI/UI/Generate Screen Registry.");
            }

            if (!descriptor.AllowMultiple && m_singletonHandles.TryGetValue(screenType, out UIScreenHandle existingHandle))
            {
                if (m_activeScreens.TryGetValue(existingHandle.Id, out ScreenBase existingScreen))
                {
                    await CloseScreensForSingleModeAsync(descriptor, existingHandle);
                    await existingScreen.InternalOpenAsync(args ?? UIScreenArgs.Empty, cancellationToken);
                    return existingHandle;
                }
            }

            await CloseScreensForSingleModeAsync(descriptor, default);
            Transform layerRoot = m_layerResolver(descriptor.Layer);
            if (layerRoot == null)
            {
                throw new InvalidOperationException($"UI layer root '{descriptor.Layer}' was not resolved.");
            }

            UIScreenHandle handle = new UIScreenHandle(++m_nextHandleId, screenType);
            ScreenBase screen = m_factory.Create(screenType);
            var context = new UIScreenContext(m_assets, m_events, m_tags, this, layerRoot, descriptor, handle);
            await screen.InternalInitializeAsync(context, cancellationToken);
            await screen.InternalOpenAsync(args ?? UIScreenArgs.Empty, cancellationToken);

            m_activeScreens.Add(handle.Id, screen);
            if (!descriptor.AllowMultiple)
            {
                m_singletonHandles[screenType] = handle;
            }

            m_stack.Push(descriptor);
            return handle;
        }


        private async Task CloseScreensForSingleModeAsync(UIScreenDescriptor openingDescriptor, UIScreenHandle excludedHandle)
        {
            if (openingDescriptor.ScreenMode != UIScreenMode.Single)
            {
                return;
            }

            var handles = new List<UIScreenHandle>();
            foreach (ScreenBase screen in m_activeScreens.Values)
            {
                if (screen == null || !screen.Handle.IsValid || screen.Handle.Equals(excludedHandle))
                {
                    continue;
                }

                UIScreenDescriptor descriptor = screen.Descriptor;
                if (descriptor.Layer == openingDescriptor.Layer && descriptor.ScreenMode == UIScreenMode.Single)
                {
                    handles.Add(screen.Handle);
                }
            }

            for (int i = 0; i < handles.Count; i++)
            {
                await CloseAsync(handles[i]);
            }
        }

        public async Task CloseAsync(UIScreenHandle handle)
        {
            if (!handle.IsValid || !m_activeScreens.TryGetValue(handle.Id, out ScreenBase screen))
            {
                return;
            }

            await screen.InternalCloseAsync();
            if (screen.Descriptor.CacheMode == UICacheMode.DestroyOnClose)
            {
                await DestroyAsync(handle);
            }
        }

        public async Task DestroyAsync(UIScreenHandle handle)
        {
            if (!handle.IsValid || !m_activeScreens.TryGetValue(handle.Id, out ScreenBase screen))
            {
                return;
            }

            await screen.InternalDestroyAsync();
            m_activeScreens.Remove(handle.Id);
            m_singletonHandles.Remove(handle.ScreenType);
            m_stack.Remove(handle.ScreenType);
        }

        public async Task CloseAllAsync()
        {
            var handles = new List<UIScreenHandle>();
            foreach (ScreenBase screen in m_activeScreens.Values)
            {
                handles.Add(screen.Handle);
            }

            for (int i = 0; i < handles.Count; i++)
            {
                await DestroyAsync(handles[i]);
            }
        }

        public UIScreenDebugSnapshot GetDebugSnapshot()
        {
            return new UIScreenDebugSnapshot(
                m_registry.Count,
                m_activeScreens.Count,
                m_stack.ScreenStack.Count,
                m_stack.PopupStack.Count);
        }
    }
}
