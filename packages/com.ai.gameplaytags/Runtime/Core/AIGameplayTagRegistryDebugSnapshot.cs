using System;

namespace AI.GameplayTags
{
    public sealed class AIGameplayTagRegistryDebugSnapshot
    {
        public AIGameplayTagRegistryDebugSnapshot(AIGameplayTagRegistryDebugEntry[] entries)
        {
            Entries = entries ?? Array.Empty<AIGameplayTagRegistryDebugEntry>();
        }

        public AIGameplayTagRegistryDebugEntry[] Entries { get; }
    }

    public readonly struct AIGameplayTagRegistryDebugEntry
    {
        public AIGameplayTagRegistryDebugEntry(
            int id,
            string path,
            int parentId,
            string description,
            string domain,
            string owner,
            bool deprecated)
        {
            Id = id;
            Path = path;
            ParentId = parentId;
            Description = description;
            Domain = domain;
            Owner = owner;
            Deprecated = deprecated;
        }

        public int Id { get; }

        public string Path { get; }

        public int ParentId { get; }

        public string Description { get; }

        public string Domain { get; }

        public string Owner { get; }

        public bool Deprecated { get; }
    }
}
