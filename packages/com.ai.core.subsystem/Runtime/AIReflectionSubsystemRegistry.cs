using System;
using System.Collections.Generic;
using System.Reflection;

namespace AI.Core.Subsystem
{
    public sealed class AIReflectionSubsystemRegistry : IAISubsystemRegistry
    {
        public IEnumerable<Type> EnumerateSystemTypes()
        {
            foreach (Type type in EnumerateLoadableTypes())
            {
                if (type != null)
                {
                    yield return type;
                }
            }
        }

        public IEnumerable<Type> EnumerateComponentTypes()
        {
            foreach (Type type in EnumerateLoadableTypes())
            {
                if (type != null)
                {
                    yield return type;
                }
            }
        }

        private static IEnumerable<Type> EnumerateLoadableTypes()
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int assemblyIndex = 0; assemblyIndex < assemblies.Length; assemblyIndex++)
            {
                Type[] types;
                try
                {
                    types = assemblies[assemblyIndex].GetTypes();
                }
                catch (ReflectionTypeLoadException exception)
                {
                    types = exception.Types;
                }

                if (types == null)
                {
                    continue;
                }

                for (int typeIndex = 0; typeIndex < types.Length; typeIndex++)
                {
                    if (types[typeIndex] != null)
                    {
                        yield return types[typeIndex];
                    }
                }
            }
        }
    }
}
