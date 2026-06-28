using System.Collections.Generic;
using AI.Core.Subsystem;
using AI.Event.Subsystem;
using AI.GameplayTags;
using AI.GameplayTags.Definitions;
using UnityEngine.Scripting;

namespace AI.Framework.GameplayTags
{
    [Preserve]
    [AISubsystem(priority: -80, phase: AISubsystemPhase.Core)]
    [AISubsystemDependency(typeof(AIEventSystem))]
    public sealed class AIGameplayTagSystem : AIGameInstanceSubsystem
    {
        private readonly AIGameplayTagRegistry m_registry = new AIGameplayTagRegistry();
        private readonly Dictionary<int, AIGameplayTagContainer> m_ownerTags = new Dictionary<int, AIGameplayTagContainer>();

        public AIGameplayTagRegistry Registry => m_registry;

        public AIGameplayTag RegisterTag(string path, string description = null, string domain = null, string owner = null, bool deprecated = false)
        {
            return m_registry.Register(path, description, domain, owner, deprecated);
        }

        public bool TryGetTag(string path, out AIGameplayTag tag)
        {
            return m_registry.TryGetTag(path, out tag);
        }

        public AIGameplayTag GetRequiredTag(string path)
        {
            return m_registry.GetRequiredTag(path);
        }

        public AIGameplayTagContainer GetOwnerTags(int ownerId)
        {
            if (!m_ownerTags.TryGetValue(ownerId, out AIGameplayTagContainer container))
            {
                container = new AIGameplayTagContainer();
                m_ownerTags.Add(ownerId, container);
            }

            return container;
        }

        public bool AddOwnerTag(int ownerId, AIGameplayTag tag)
        {
            AIGameplayTagContainer container = GetOwnerTags(ownerId);
            if (!container.AddTag(tag))
            {
                return false;
            }

            AIEventSystem eventSystem = GetSubsystem<AIEventSystem>();
            if (eventSystem != null)
            {
                var eventData = new GameplayTagAddedEvent(ownerId, tag);
                eventSystem.Publish(in eventData);
            }

            return true;
        }

        public bool RemoveOwnerTag(int ownerId, AIGameplayTag tag)
        {
            if (!m_ownerTags.TryGetValue(ownerId, out AIGameplayTagContainer container) || !container.RemoveTag(tag))
            {
                return false;
            }

            AIEventSystem eventSystem = GetSubsystem<AIEventSystem>();
            if (eventSystem != null)
            {
                var eventData = new GameplayTagRemovedEvent(ownerId, tag);
                eventSystem.Publish(in eventData);
            }

            return true;
        }

        public AIGameplayTagRegistryDebugSnapshot GetDebugSnapshot()
        {
            return m_registry.GetDebugSnapshot();
        }

        protected override void OnInitialize()
        {
            m_registry.RegisterDefaults(AIGameplayTagDefaults.Definitions);
        }

        protected override void OnShutdown()
        {
            m_ownerTags.Clear();
        }
    }
}
