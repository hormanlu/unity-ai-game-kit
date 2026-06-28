using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AI.Core.Subsystem
{
    public sealed class AISubsystemManager
    {
        private readonly Dictionary<Type, AISubsystemDescriptor> m_descriptors = new Dictionary<Type, AISubsystemDescriptor>();
        private readonly Dictionary<Type, AISubsystemBase> m_systems = new Dictionary<Type, AISubsystemBase>();
        private readonly List<AISubsystemBase> m_orderedSystems = new List<AISubsystemBase>();
        private readonly List<AISubsystemBase> m_updateSystems = new List<AISubsystemBase>();
        private readonly List<AISubsystemBase> m_lateUpdateSystems = new List<AISubsystemBase>();
        private readonly List<AISubsystemBase> m_fixedUpdateSystems = new List<AISubsystemBase>();
        private AISubsystemContext m_context;

        public bool IsInitialized { get; private set; }

        public IReadOnlyList<AISubsystemBase> Systems => m_orderedSystems;

        public Type HostType => m_context == null ? AISubsystemTypeUtility.GameInstanceHostType : m_context.HostType;

        public void Initialize(
            MonoBehaviour entry,
            Type hostType,
            IAISubsystemRegistry registry = null,
            Func<Type, bool> additionalSystemFilter = null)
        {
            if (IsInitialized)
            {
                return;
            }

            if (!AISubsystemTypeUtility.IsRuntimeHostType(hostType))
            {
                throw new InvalidOperationException($"Unsupported subsystem host type: {hostType}.");
            }

            registry ??= new AIReflectionSubsystemRegistry();
            m_context = new AISubsystemContext(entry, hostType, this);
            DiscoverSubsystems(registry, additionalSystemFilter);
            DiscoverComponents(registry);

            for (int index = 0; index < m_orderedSystems.Count; index++)
            {
                AISubsystemBase subsystem = m_orderedSystems[index];
                if (subsystem.AutoInitialize)
                {
                    subsystem.InitializeSubsystem();
                }
            }

            for (int index = 0; index < m_orderedSystems.Count; index++)
            {
                AISubsystemBase subsystem = m_orderedSystems[index];
                if (subsystem.AutoInitialize)
                {
                    subsystem.StartSubsystem();
                }
            }

            RebuildTickCaches();
            IsInitialized = true;
            Debug.Log($"AISubsystemManager initialized. Host={AISubsystemTypeUtility.GetHostDisplayName(hostType)}, SubsystemCount={m_orderedSystems.Count}");
        }

        public T GetSystem<T>()
            where T : AISubsystemBase
        {
            if (m_systems.TryGetValue(typeof(T), out AISubsystemBase subsystem))
            {
                return (T)subsystem;
            }

            return null;
        }

        public AISubsystemBase GetSystem(Type subsystemType)
        {
            if (subsystemType == null)
            {
                return null;
            }

            m_systems.TryGetValue(subsystemType, out AISubsystemBase subsystem);
            return subsystem;
        }

        public bool HasSystem<T>()
            where T : AISubsystemBase
        {
            return m_systems.ContainsKey(typeof(T));
        }

        public bool HasSystem(Type subsystemType)
        {
            return subsystemType != null && m_systems.ContainsKey(subsystemType);
        }

        public AISubsystemBase AddSystem(Type subsystemType, IAISubsystemRegistry registry = null)
        {
            if (m_context == null)
            {
                throw new InvalidOperationException("Subsystem manager has not been initialized.");
            }

            if (subsystemType == null)
            {
                throw new ArgumentNullException(nameof(subsystemType));
            }

            if (m_systems.ContainsKey(subsystemType))
            {
                throw new InvalidOperationException($"Subsystem {subsystemType.Name} is already registered.");
            }

            registry ??= new AIReflectionSubsystemRegistry();
            AISubsystemDescriptor descriptor = CreateDescriptor(subsystemType);

            if (descriptor.Attribute == null)
            {
                throw new InvalidOperationException($"Subsystem {subsystemType.Name} is missing AISubsystemAttribute.");
            }

            if (descriptor.HostType != m_context.HostType)
            {
                throw new InvalidOperationException(
                    $"Subsystem {subsystemType.Name} belongs to host {AISubsystemTypeUtility.GetHostDisplayName(descriptor.HostType)} and cannot be added to {AISubsystemTypeUtility.GetHostDisplayName(m_context.HostType)}.");
            }

            for (int index = 0; index < descriptor.Dependencies.Length; index++)
            {
                Type dependencyType = descriptor.Dependencies[index];
                Type dependencyHostType = AISubsystemTypeUtility.ResolveHostType(dependencyType);
                if (dependencyHostType == m_context.HostType && !m_systems.ContainsKey(dependencyType))
                {
                    throw new InvalidOperationException(
                        $"Subsystem {subsystemType.Name} depends on {dependencyType.Name}, but that subsystem is not registered.");
                }
            }

            AISubsystemBase subsystem = CreateSubsystemInstance(descriptor);
            m_descriptors[subsystemType] = descriptor;
            m_systems[subsystemType] = subsystem;
            ReorderSystems();
            DiscoverComponentsForSubsystem(registry, subsystemType);

            if (subsystem.AutoInitialize)
            {
                subsystem.InitializeSubsystem();
                subsystem.StartSubsystem();
            }

            RebuildTickCaches();
            return subsystem;
        }

        public bool RemoveSystem(Type subsystemType)
        {
            if (subsystemType == null || !m_systems.TryGetValue(subsystemType, out AISubsystemBase subsystem))
            {
                return false;
            }

            subsystem.ShutdownSubsystem();
            m_systems.Remove(subsystemType);
            m_descriptors.Remove(subsystemType);
            ReorderSystems();
            RebuildTickCaches();
            return true;
        }

        public void Shutdown()
        {
            if (!IsInitialized)
            {
                return;
            }

            for (int index = m_orderedSystems.Count - 1; index >= 0; index--)
            {
                m_orderedSystems[index].ShutdownSubsystem();
            }

            m_descriptors.Clear();
            m_systems.Clear();
            m_orderedSystems.Clear();
            m_updateSystems.Clear();
            m_lateUpdateSystems.Clear();
            m_fixedUpdateSystems.Clear();

            m_context = null;
            IsInitialized = false;
        }

        internal void ExecuteUpdate(float deltaTime)
        {
            for (int index = 0; index < m_updateSystems.Count; index++)
            {
                m_updateSystems[index].ExecuteUpdate(deltaTime);
            }
        }

        internal void ExecuteLateUpdate(float deltaTime)
        {
            for (int index = 0; index < m_lateUpdateSystems.Count; index++)
            {
                m_lateUpdateSystems[index].ExecuteLateUpdate(deltaTime);
            }
        }

        internal void ExecuteFixedUpdate(float deltaTime)
        {
            for (int index = 0; index < m_fixedUpdateSystems.Count; index++)
            {
                m_fixedUpdateSystems[index].ExecuteFixedUpdate(deltaTime);
            }
        }

        private void DiscoverSubsystems(IAISubsystemRegistry registry, Func<Type, bool> additionalSystemFilter)
        {
            List<AISubsystemDescriptor> descriptors = registry.EnumerateSystemTypes()
                .Where(type => type != null && !type.IsAbstract && typeof(AISubsystemBase).IsAssignableFrom(type))
                .Select(CreateDescriptor)
                .Where(item => item.Attribute != null
                               && item.HostType == m_context.HostType
                               && (additionalSystemFilter == null || additionalSystemFilter(item.SubsystemType)))
                .ToList();

            foreach (AISubsystemDescriptor descriptor in OrderDescriptors(descriptors, m_context.HostType))
            {
                AISubsystemBase subsystem = CreateSubsystemInstance(descriptor);
                m_descriptors.Add(descriptor.SubsystemType, descriptor);
                m_systems.Add(descriptor.SubsystemType, subsystem);
            }

            ReorderSystems();
        }

        private void DiscoverComponents(IAISubsystemRegistry registry)
        {
            List<Type> subsystemTypes = m_orderedSystems.Select(system => system.GetType()).ToList();
            for (int index = 0; index < subsystemTypes.Count; index++)
            {
                DiscoverComponentsForSubsystem(registry, subsystemTypes[index]);
            }
        }

        private void DiscoverComponentsForSubsystem(IAISubsystemRegistry registry, Type subsystemType)
        {
            if (registry == null || subsystemType == null || !m_systems.TryGetValue(subsystemType, out AISubsystemBase subsystem))
            {
                return;
            }

            List<AIComponentRegistration> registrations = GetRegistrationsForSubsystem(registry, subsystemType);
            for (int index = 0; index < registrations.Count; index++)
            {
                AIComponentRegistration registration = registrations[index];
                AIComponentBase component = (AIComponentBase)Activator.CreateInstance(registration.ComponentType);
                subsystem.AttachComponent(component, registration.IsPrimaryBinding);
            }
        }

        private static List<AIComponentRegistration> GetRegistrationsForSubsystem(IAISubsystemRegistry registry, Type subsystemType)
        {
            List<AIComponentRegistration> registrations = new List<AIComponentRegistration>();
            List<Type> componentTypes = registry.EnumerateComponentTypes()
                .Where(type => type != null && !type.IsAbstract && typeof(AIComponentBase).IsAssignableFrom(type))
                .ToList();

            for (int index = 0; index < componentTypes.Count; index++)
            {
                Type componentType = componentTypes[index];
                AIComponentBindAttribute binding = (AIComponentBindAttribute)Attribute.GetCustomAttribute(componentType, typeof(AIComponentBindAttribute));
                if (binding == null || !binding.AutoRegister)
                {
                    continue;
                }

                RegisterBinding(registrations, componentType, subsystemType, binding.PrimarySubsystemType, true, binding.Priority);
                Type[] additionalSubsystemTypes = binding.AdditionalSubsystemTypes ?? Array.Empty<Type>();
                for (int extraIndex = 0; extraIndex < additionalSubsystemTypes.Length; extraIndex++)
                {
                    RegisterBinding(registrations, componentType, subsystemType, additionalSubsystemTypes[extraIndex], false, binding.Priority);
                }
            }

            return registrations.OrderBy(item => item.Priority).ToList();
        }

        private static void RegisterBinding(
            List<AIComponentRegistration> registrations,
            Type componentType,
            Type targetSubsystemType,
            Type subsystemType,
            bool isPrimaryBinding,
            int priority)
        {
            if (subsystemType == null
                || targetSubsystemType != subsystemType
                || !typeof(AISubsystemBase).IsAssignableFrom(subsystemType))
            {
                return;
            }

            registrations.Add(new AIComponentRegistration(componentType, subsystemType, isPrimaryBinding, priority));
        }

        private void RebuildTickCaches()
        {
            m_updateSystems.Clear();
            m_lateUpdateSystems.Clear();
            m_fixedUpdateSystems.Clear();

            for (int index = 0; index < m_orderedSystems.Count; index++)
            {
                AISubsystemBase subsystem = m_orderedSystems[index];
                AITickMode tickMode = subsystem.TickMode;
                if ((tickMode & AITickMode.Update) != 0)
                {
                    m_updateSystems.Add(subsystem);
                }

                if ((tickMode & AITickMode.LateUpdate) != 0)
                {
                    m_lateUpdateSystems.Add(subsystem);
                }

                if ((tickMode & AITickMode.FixedUpdate) != 0)
                {
                    m_fixedUpdateSystems.Add(subsystem);
                }
            }
        }

        private AISubsystemDescriptor CreateDescriptor(Type subsystemType)
        {
            return new AISubsystemDescriptor(
                subsystemType,
                AISubsystemTypeUtility.ResolveHostType(subsystemType),
                (AISubsystemAttribute)Attribute.GetCustomAttribute(subsystemType, typeof(AISubsystemAttribute)),
                Attribute.GetCustomAttributes(subsystemType, typeof(AISubsystemDependencyAttribute))
                    .OfType<AISubsystemDependencyAttribute>()
                    .Select(attr => attr.DependencySubsystemType)
                    .Where(typeValue => typeValue != null)
                    .ToArray());
        }

        private AISubsystemBase CreateSubsystemInstance(AISubsystemDescriptor descriptor)
        {
            AISubsystemBase subsystem = (AISubsystemBase)Activator.CreateInstance(descriptor.SubsystemType);
            subsystem.ConfigureSubsystem(m_context, descriptor.Attribute);
            return subsystem;
        }

        private void ReorderSystems()
        {
            m_orderedSystems.Clear();
            foreach (AISubsystemDescriptor descriptor in OrderDescriptors(m_descriptors.Values.ToList(), m_context.HostType))
            {
                if (m_systems.TryGetValue(descriptor.SubsystemType, out AISubsystemBase subsystem))
                {
                    m_orderedSystems.Add(subsystem);
                }
            }
        }

        private static IEnumerable<AISubsystemDescriptor> OrderDescriptors(IReadOnlyList<AISubsystemDescriptor> descriptors, Type hostType)
        {
            Dictionary<Type, AISubsystemDescriptor> descriptorMap = descriptors.ToDictionary(item => item.SubsystemType);
            Dictionary<Type, VisitState> visitStates = new Dictionary<Type, VisitState>();
            List<AISubsystemDescriptor> ordered = new List<AISubsystemDescriptor>();

            foreach (AISubsystemDescriptor descriptor in descriptors
                         .OrderBy(item => item.Attribute.Phase)
                         .ThenBy(item => item.Attribute.Priority)
                         .ThenBy(item => item.SubsystemType.Name))
            {
                VisitDescriptor(descriptor, hostType, descriptorMap, visitStates, ordered);
            }

            return ordered;
        }

        private static void VisitDescriptor(
            AISubsystemDescriptor descriptor,
            Type hostType,
            IReadOnlyDictionary<Type, AISubsystemDescriptor> descriptorMap,
            IDictionary<Type, VisitState> visitStates,
            ICollection<AISubsystemDescriptor> ordered)
        {
            if (visitStates.TryGetValue(descriptor.SubsystemType, out VisitState state))
            {
                if (state == VisitState.Visited)
                {
                    return;
                }

                if (state == VisitState.Visiting)
                {
                    throw new InvalidOperationException($"Circular subsystem dependency detected on {descriptor.SubsystemType.Name}.");
                }
            }

            visitStates[descriptor.SubsystemType] = VisitState.Visiting;
            for (int index = 0; index < descriptor.Dependencies.Length; index++)
            {
                Type dependencyType = descriptor.Dependencies[index];
                if (!descriptorMap.TryGetValue(dependencyType, out AISubsystemDescriptor dependency))
                {
                    if (AISubsystemTypeUtility.ResolveHostType(dependencyType) != hostType)
                    {
                        continue;
                    }

                    Debug.LogWarning($"Subsystem dependency {dependencyType.Name} for {descriptor.SubsystemType.Name} was not discovered.");
                    continue;
                }

                VisitDescriptor(dependency, hostType, descriptorMap, visitStates, ordered);
            }

            visitStates[descriptor.SubsystemType] = VisitState.Visited;
            ordered.Add(descriptor);
        }

        private readonly struct AIComponentRegistration
        {
            public AIComponentRegistration(Type componentType, Type subsystemType, bool isPrimaryBinding, int priority)
            {
                ComponentType = componentType;
                SubsystemType = subsystemType;
                IsPrimaryBinding = isPrimaryBinding;
                Priority = priority;
            }

            public Type ComponentType { get; }

            public Type SubsystemType { get; }

            public bool IsPrimaryBinding { get; }

            public int Priority { get; }
        }

        private readonly struct AISubsystemDescriptor
        {
            public AISubsystemDescriptor(Type subsystemType, Type hostType, AISubsystemAttribute attribute, Type[] dependencies)
            {
                SubsystemType = subsystemType;
                HostType = hostType;
                Attribute = attribute;
                Dependencies = dependencies ?? Array.Empty<Type>();
            }

            public Type SubsystemType { get; }

            public Type HostType { get; }

            public AISubsystemAttribute Attribute { get; }

            public Type[] Dependencies { get; }
        }

        private enum VisitState
        {
            None = 0,
            Visiting = 1,
            Visited = 2
        }
    }
}
