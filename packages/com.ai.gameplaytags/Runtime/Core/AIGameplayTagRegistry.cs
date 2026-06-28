using System;
using System.Collections.Generic;

namespace AI.GameplayTags
{
    public sealed class AIGameplayTagRegistry
    {
        private readonly Dictionary<string, int> m_pathToId = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<TagRecord> m_records = new List<TagRecord>();

        public int Count => m_records.Count;

        public AIGameplayTag Register(string path, string description = null, string domain = null, string owner = null, bool deprecated = false)
        {
            ValidatePath(path);

            if (m_pathToId.TryGetValue(path, out int existingId))
            {
                return new AIGameplayTag(existingId);
            }

            AIGameplayTag parent = RegisterParentIfNeeded(path);
            int id = m_records.Count + 1;
            m_records.Add(new TagRecord(path, parent.Id, description, domain, owner, deprecated));
            m_pathToId.Add(path, id);
            return new AIGameplayTag(id);
        }

        public void RegisterDefaults(IEnumerable<AIGameplayTagDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            foreach (AIGameplayTagDefinition definition in definitions)
            {
                Register(definition.Path, definition.Description, definition.Domain, definition.Owner, definition.Deprecated);
            }
        }

        public bool TryGetTag(string path, out AIGameplayTag tag)
        {
            if (!string.IsNullOrWhiteSpace(path) && m_pathToId.TryGetValue(path, out int id))
            {
                tag = new AIGameplayTag(id);
                return true;
            }

            tag = AIGameplayTag.Invalid;
            return false;
        }

        public AIGameplayTag GetRequiredTag(string path)
        {
            if (TryGetTag(path, out AIGameplayTag tag))
            {
                return tag;
            }

            throw new InvalidOperationException($"Gameplay tag is not registered: {path}.");
        }

        public bool IsRegistered(AIGameplayTag tag)
        {
            return tag.Id > 0 && tag.Id <= m_records.Count;
        }

        public string GetPath(AIGameplayTag tag)
        {
            return IsRegistered(tag) ? m_records[tag.Id - 1].Path : string.Empty;
        }

        public AIGameplayTag GetParent(AIGameplayTag tag)
        {
            if (!IsRegistered(tag))
            {
                return AIGameplayTag.Invalid;
            }

            int parentId = m_records[tag.Id - 1].ParentId;
            return parentId > 0 ? new AIGameplayTag(parentId) : AIGameplayTag.Invalid;
        }

        public bool MatchesTag(AIGameplayTag tag, AIGameplayTag queryTag)
        {
            if (!IsRegistered(tag) || !IsRegistered(queryTag))
            {
                return false;
            }

            int currentId = tag.Id;
            while (currentId > 0)
            {
                if (currentId == queryTag.Id)
                {
                    return true;
                }

                currentId = m_records[currentId - 1].ParentId;
            }

            return false;
        }

        public AIGameplayTagRegistryDebugSnapshot GetDebugSnapshot()
        {
            var entries = new AIGameplayTagRegistryDebugEntry[m_records.Count];
            for (int index = 0; index < m_records.Count; index++)
            {
                TagRecord record = m_records[index];
                entries[index] = new AIGameplayTagRegistryDebugEntry(
                    index + 1,
                    record.Path,
                    record.ParentId,
                    record.Description,
                    record.Domain,
                    record.Owner,
                    record.Deprecated);
            }

            return new AIGameplayTagRegistryDebugSnapshot(entries);
        }

        private AIGameplayTag RegisterParentIfNeeded(string path)
        {
            int separatorIndex = path.LastIndexOf('.');
            if (separatorIndex <= 0)
            {
                return AIGameplayTag.Invalid;
            }

            string parentPath = path.Substring(0, separatorIndex);
            return Register(parentPath);
        }

        private static void ValidatePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Gameplay tag path cannot be empty.", nameof(path));
            }

            if (path.StartsWith(".", StringComparison.Ordinal) || path.EndsWith(".", StringComparison.Ordinal) || path.Contains(".."))
            {
                throw new ArgumentException($"Invalid gameplay tag path: {path}.", nameof(path));
            }
        }

        private readonly struct TagRecord
        {
            public TagRecord(string path, int parentId, string description, string domain, string owner, bool deprecated)
            {
                Path = path;
                ParentId = parentId;
                Description = description;
                Domain = domain;
                Owner = owner;
                Deprecated = deprecated;
            }

            public string Path { get; }

            public int ParentId { get; }

            public string Description { get; }

            public string Domain { get; }

            public string Owner { get; }

            public bool Deprecated { get; }
        }
    }
}
