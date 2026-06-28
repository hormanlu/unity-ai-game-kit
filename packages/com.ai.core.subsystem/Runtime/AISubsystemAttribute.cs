using System;

namespace AI.Core.Subsystem
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class AISubsystemAttribute : Attribute
    {
        public AISubsystemAttribute(
            int priority = 0,
            AISubsystemPhase phase = AISubsystemPhase.Core,
            bool autoInitialize = true)
        {
            Priority = priority;
            Phase = phase;
            AutoInitialize = autoInitialize;
        }

        public int Priority { get; }

        public AISubsystemPhase Phase { get; }

        public bool AutoInitialize { get; }
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class AIRuntimeEditableAttribute : Attribute
    {
    }
}
