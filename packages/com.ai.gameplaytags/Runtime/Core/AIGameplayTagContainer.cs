using System.Collections.Generic;

namespace AI.GameplayTags
{
    public sealed class AIGameplayTagContainer
    {
        private readonly List<AIGameplayTag> m_tags = new List<AIGameplayTag>();

        public int Count => m_tags.Count;

        public bool AddTag(AIGameplayTag tag)
        {
            if (!tag.IsValid || HasTagExact(tag))
            {
                return false;
            }

            m_tags.Add(tag);
            return true;
        }

        public bool RemoveTag(AIGameplayTag tag)
        {
            for (int index = 0; index < m_tags.Count; index++)
            {
                if (m_tags[index] == tag)
                {
                    m_tags.RemoveAt(index);
                    return true;
                }
            }

            return false;
        }

        public void Clear()
        {
            m_tags.Clear();
        }

        public AIGameplayTag GetTagAt(int index)
        {
            return m_tags[index];
        }

        public bool HasTagExact(AIGameplayTag tag)
        {
            for (int index = 0; index < m_tags.Count; index++)
            {
                if (m_tags[index] == tag)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasTag(AIGameplayTag tag)
        {
            return MatchesTag(tag, null);
        }

        public bool HasTag(AIGameplayTag tag, AIGameplayTagRegistry registry)
        {
            return MatchesTag(tag, registry);
        }

        public bool MatchesTag(AIGameplayTag tag, AIGameplayTagRegistry registry)
        {
            if (!tag.IsValid)
            {
                return false;
            }

            for (int index = 0; index < m_tags.Count; index++)
            {
                if (registry == null ? m_tags[index] == tag : registry.MatchesTag(m_tags[index], tag))
                {
                    return true;
                }
            }

            return false;
        }

        public bool MatchesQuery(AIGameplayTagQuery query, AIGameplayTagRegistry registry)
        {
            return query != null && query.Matches(this, registry);
        }

        public bool HasAll(AIGameplayTag[] tags, AIGameplayTagRegistry registry)
        {
            if (tags == null)
            {
                return true;
            }

            for (int index = 0; index < tags.Length; index++)
            {
                if (!MatchesTag(tags[index], registry))
                {
                    return false;
                }
            }

            return true;
        }

        public bool HasAny(AIGameplayTag[] tags, AIGameplayTagRegistry registry)
        {
            if (tags == null || tags.Length == 0)
            {
                return false;
            }

            for (int index = 0; index < tags.Length; index++)
            {
                if (MatchesTag(tags[index], registry))
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasNone(AIGameplayTag[] tags, AIGameplayTagRegistry registry)
        {
            if (tags == null)
            {
                return true;
            }

            for (int index = 0; index < tags.Length; index++)
            {
                if (MatchesTag(tags[index], registry))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
