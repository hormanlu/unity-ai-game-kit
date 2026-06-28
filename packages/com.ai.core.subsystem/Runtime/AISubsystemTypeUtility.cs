using System;

namespace AI.Core.Subsystem
{
    public static class AISubsystemTypeUtility
    {
        internal static readonly Type GameInstanceHostType = typeof(AIGameInstanceSubsystem);
        internal static readonly Type WorldHostType = typeof(AIWorldSubsystem);
        internal static readonly Type FeatureHostType = typeof(AIFeatureSubsystem);

        private static readonly Type[] s_runtimeHostTypes =
        {
            GameInstanceHostType,
            WorldHostType,
            FeatureHostType
        };

        public static Type[] RuntimeHostTypes => s_runtimeHostTypes;

        public static Type ResolveHostType(Type subsystemType)
        {
            if (subsystemType == null || !typeof(AISubsystemBase).IsAssignableFrom(subsystemType))
            {
                return null;
            }

            for (int index = 0; index < s_runtimeHostTypes.Length; index++)
            {
                Type hostType = s_runtimeHostTypes[index];
                if (hostType.IsAssignableFrom(subsystemType))
                {
                    return hostType;
                }
            }

            return null;
        }

        public static bool IsRuntimeHostType(Type hostType)
        {
            if (hostType == null)
            {
                return false;
            }

            for (int index = 0; index < s_runtimeHostTypes.Length; index++)
            {
                if (hostType == s_runtimeHostTypes[index])
                {
                    return true;
                }
            }

            return false;
        }

        public static bool PersistAcrossScenes(Type hostType)
        {
            return true;
        }

        public static string GetHostDisplayName(Type hostType)
        {
            if (hostType == GameInstanceHostType)
            {
                return "GameInstance";
            }

            if (hostType == WorldHostType)
            {
                return "World";
            }

            if (hostType == FeatureHostType)
            {
                return "Feature";
            }

            return hostType == null ? "Unknown" : hostType.Name;
        }

        public static string GetHostObjectName(Type hostType)
        {
            return "RuntimeSystemHost";
        }

    }
}
