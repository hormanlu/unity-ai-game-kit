using System;

namespace AI.Core.Subsystem
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class AIComponentBindAttribute : Attribute
    {
        public AIComponentBindAttribute(Type primarySubsystemType, params Type[] additionalSubsystemTypes)
        {
            PrimarySubsystemType = primarySubsystemType;
            AdditionalSubsystemTypes = additionalSubsystemTypes ?? Array.Empty<Type>();
        }

        public Type PrimarySubsystemType { get; }

        public Type[] AdditionalSubsystemTypes { get; }

        public bool AutoRegister { get; set; } = true;

        public int Priority { get; set; } = 0;
    }
}
