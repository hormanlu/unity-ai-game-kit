using System;
using UnityEngine;

namespace AI.Core.Subsystem
{
    public sealed class AISubsystemContext
    {
        internal AISubsystemContext(
            MonoBehaviour entry,
            Type hostType,
            AISubsystemManager manager)
        {
            Entry = entry;
            HostType = hostType;
            Manager = manager;
        }

        public MonoBehaviour Entry { get; }

        public Type HostType { get; }

        public AISubsystemManager Manager { get; }

        public T GetSubsystem<T>()
            where T : AISubsystemBase
        {
            return Manager.GetSystem<T>();
        }
    }
}
