using System;

namespace AI.Core.Subsystem
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class AISubsystemDependencyAttribute : Attribute
    {
        public AISubsystemDependencyAttribute(Type dependencySubsystemType)
        {
            DependencySubsystemType = dependencySubsystemType;
        }

        public Type DependencySubsystemType { get; }
    }
}
