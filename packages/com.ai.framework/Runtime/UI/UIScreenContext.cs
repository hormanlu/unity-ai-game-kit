using AI.Assets;
using AI.Event;
using AI.Framework.GameplayTags;
using AI.UI;
using UnityEngine;

namespace AI.Framework.UI
{
    public sealed class UIScreenContext
    {
        public UIScreenContext(
            IAIAssetProvider assets,
            IAIEventBus events,
            AIGameplayTagSystem tags,
            UIScreenRuntime runtime,
            Transform layerRoot,
            UIScreenDescriptor descriptor,
            UIScreenHandle handle)
        {
            Assets = assets;
            Events = events;
            Tags = tags;
            Runtime = runtime;
            LayerRoot = layerRoot;
            Descriptor = descriptor;
            Handle = handle;
        }

        public IAIAssetProvider Assets { get; }

        public IAIEventBus Events { get; }

        public AIGameplayTagSystem Tags { get; }

        public UIScreenRuntime Runtime { get; }

        public Transform LayerRoot { get; }

        public UIScreenDescriptor Descriptor { get; }

        public UIScreenHandle Handle { get; }
    }
}
