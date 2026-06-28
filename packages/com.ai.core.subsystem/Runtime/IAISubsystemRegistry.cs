using System;
using System.Collections.Generic;

namespace AI.Core.Subsystem
{
    public interface IAISubsystemRegistry
    {
        IEnumerable<Type> EnumerateSystemTypes();

        IEnumerable<Type> EnumerateComponentTypes();
    }
}
