using System;
using System.Collections.Generic;
using UnityEngine;

namespace AI.Core.Subsystem
{
    public static class AISubsystemRuntime
    {
        private static readonly Dictionary<Type, AISubsystemManager> s_managers = new Dictionary<Type, AISubsystemManager>();
        private static AISubsystemHost s_host;

        internal static void RegisterManager(Type hostType, AISubsystemManager manager)
        {
            if (manager == null)
            {
                throw new ArgumentNullException(nameof(manager));
            }

            s_managers[hostType] = manager;
        }

        internal static void UnregisterManager(Type hostType, AISubsystemManager manager)
        {
            if (manager == null)
            {
                return;
            }

            if (s_managers.TryGetValue(hostType, out AISubsystemManager existing) && ReferenceEquals(existing, manager))
            {
                s_managers.Remove(hostType);
            }
        }

        internal static bool TryGetHost(out AISubsystemHost host)
        {
            host = s_host;
            return host != null;
        }

        internal static void RegisterHost(AISubsystemHost host)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            s_host = host;
        }

        internal static void UnregisterHost(AISubsystemHost host)
        {
            if (host == null)
            {
                return;
            }

            if (ReferenceEquals(s_host, host))
            {
                s_host = null;
            }
        }

        internal static AISubsystemHost EnsureHost(string hostObjectName)
        {
            if (TryGetHost(out AISubsystemHost existing))
            {
                return existing;
            }

            GameObject hostObject = new GameObject(hostObjectName);
            AISubsystemHost host = hostObject.AddComponent<AISubsystemHost>();
            host.Configure();
            RegisterHost(host);
            return host;
        }

        public static AISubsystemHost Bootstrap()
        {
            return EnsureHost(AISubsystemTypeUtility.GetHostObjectName(null));
        }

        public static bool TryGetManager<TScope>(out AISubsystemManager manager)
            where TScope : AISubsystemBase
        {
            return s_managers.TryGetValue(typeof(TScope), out manager);
        }

        public static AISubsystemManager GetManager<TScope>()
            where TScope : AISubsystemBase
        {
            s_managers.TryGetValue(typeof(TScope), out AISubsystemManager manager);
            return manager;
        }

        public static T GetSystem<T>()
            where T : AISubsystemBase
        {
            return TryGetSystem(out T subsystem) ? subsystem : null;
        }

        public static bool TryGetSystem<T>(out T subsystem)
            where T : AISubsystemBase
        {
            subsystem = null;
            Type hostType = AISubsystemTypeUtility.ResolveHostType(typeof(T));
            if (hostType == null)
            {
                return false;
            }

            if (!s_managers.TryGetValue(hostType, out AISubsystemManager manager) || manager == null)
            {
                return false;
            }

            subsystem = manager.GetSystem<T>();
            return subsystem != null;
        }
    }
}
