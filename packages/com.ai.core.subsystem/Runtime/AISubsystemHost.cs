using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AI.Core.Subsystem
{
    [DisallowMultipleComponent]
    public sealed class AISubsystemHost : MonoBehaviour
    {
        private readonly Dictionary<Type, AISubsystemManager> m_managers = new Dictionary<Type, AISubsystemManager>();
        private readonly List<AISubsystemManager> m_managerList = new List<AISubsystemManager>();
        private bool m_runtimeInitialized;

        public string HostDisplayName => "Runtime";

        public int DomainCount => m_managers.Count;

        public int SystemCount => m_managerList.Sum(manager => manager.Systems.Count);

        public int ComponentCount => m_managerList.Sum(manager => manager.Systems.Sum(system => system.Components.Count));

        public IReadOnlyList<Type> DomainTypes => AISubsystemTypeUtility.RuntimeHostTypes;

        internal void Configure()
        {
            gameObject.name = AISubsystemTypeUtility.GetHostObjectName(null);
        }

        public bool TryGetManager(Type hostType, out AISubsystemManager manager)
        {
            return m_managers.TryGetValue(hostType, out manager) && manager != null;
        }

        public IReadOnlyList<AISubsystemBase> GetSystems(Type hostType)
        {
            return TryGetManager(hostType, out AISubsystemManager manager)
                ? manager.Systems
                : Array.Empty<AISubsystemBase>();
        }

        public int GetSystemCount(Type hostType)
        {
            return GetSystems(hostType).Count;
        }

        public int GetComponentCount(Type hostType)
        {
            IReadOnlyList<AISubsystemBase> systems = GetSystems(hostType);
            int count = 0;
            for (int index = 0; index < systems.Count; index++)
            {
                count += systems[index].Components.Count;
            }

            return count;
        }

        public AISubsystemBase AddSystem(Type subsystemType)
        {
            Type hostType = AISubsystemTypeUtility.ResolveHostType(subsystemType);
            AISubsystemManager manager = EnsureManager(hostType);
            return manager?.AddSystem(subsystemType);
        }

        public bool RemoveSystem(Type subsystemType)
        {
            Type hostType = AISubsystemTypeUtility.ResolveHostType(subsystemType);
            return TryGetManager(hostType, out AISubsystemManager manager) && manager.RemoveSystem(subsystemType);
        }

        public AIComponentBase AddComponent(Type subsystemType, Type componentType, bool isPrimaryBinding)
        {
            Type hostType = AISubsystemTypeUtility.ResolveHostType(subsystemType);
            if (!TryGetManager(hostType, out AISubsystemManager manager))
            {
                return null;
            }

            AISubsystemBase subsystem = manager.GetSystem(subsystemType);
            return subsystem?.RegisterComponent(componentType, isPrimaryBinding);
        }

        public bool RemoveComponent(Type subsystemType, AIComponentBase component)
        {
            Type hostType = AISubsystemTypeUtility.ResolveHostType(subsystemType);
            if (!TryGetManager(hostType, out AISubsystemManager manager))
            {
                return false;
            }

            AISubsystemBase subsystem = manager.GetSystem(subsystemType);
            return subsystem != null && subsystem.RemoveComponent(component);
        }

        internal void RefreshSceneScopedManagers(Scene scene)
        {
            if (!m_runtimeInitialized || !scene.IsValid())
            {
                return;
            }

            RebuildManager(AISubsystemTypeUtility.WorldHostType);
            RebuildManager(AISubsystemTypeUtility.FeatureHostType);
        }

        private void Awake()
        {
            Configure();
            DontDestroyOnLoad(gameObject);
            AISubsystemRuntime.RegisterHost(this);

            EnsureManager(AISubsystemTypeUtility.GameInstanceHostType);
            m_runtimeInitialized = true;
        }

        private void OnDestroy()
        {
            AISubsystemRuntime.UnregisterHost(this);

            for (int index = m_managerList.Count - 1; index >= 0; index--)
            {
                ShutdownManager(m_managerList[index].HostType);
            }

            m_managers.Clear();
            m_managerList.Clear();
            m_runtimeInitialized = false;
        }

        private void Update()
        {
            for (int index = 0; index < m_managerList.Count; index++)
            {
                m_managerList[index].ExecuteUpdate(Time.deltaTime);
            }
        }

        private void LateUpdate()
        {
            for (int index = 0; index < m_managerList.Count; index++)
            {
                m_managerList[index].ExecuteLateUpdate(Time.deltaTime);
            }
        }

        private void FixedUpdate()
        {
            for (int index = 0; index < m_managerList.Count; index++)
            {
                m_managerList[index].ExecuteFixedUpdate(Time.fixedDeltaTime);
            }
        }

        private AISubsystemManager EnsureManager(Type hostType)
        {
            if (hostType == null || !AISubsystemTypeUtility.IsRuntimeHostType(hostType))
            {
                return null;
            }

            if (m_managers.TryGetValue(hostType, out AISubsystemManager existing) && existing != null)
            {
                return existing;
            }

            AISubsystemManager manager = new AISubsystemManager();
            manager.Initialize(this, hostType);
            m_managers[hostType] = manager;
            m_managerList.Add(manager);
            AISubsystemRuntime.RegisterManager(hostType, manager);
            SortManagers();
            return manager;
        }

        private void RebuildManager(Type hostType)
        {
            ShutdownManager(hostType);
            EnsureManager(hostType);
        }

        private void ShutdownManager(Type hostType)
        {
            if (!m_managers.TryGetValue(hostType, out AISubsystemManager manager) || manager == null)
            {
                return;
            }

            AISubsystemRuntime.UnregisterManager(hostType, manager);
            manager.Shutdown();
            m_managers.Remove(hostType);
            m_managerList.Remove(manager);
        }

        private void SortManagers()
        {
            m_managerList.Sort((left, right) =>
            {
                int leftIndex = Array.IndexOf(AISubsystemTypeUtility.RuntimeHostTypes, left.HostType);
                int rightIndex = Array.IndexOf(AISubsystemTypeUtility.RuntimeHostTypes, right.HostType);
                return leftIndex.CompareTo(rightIndex);
            });
        }
    }
}
