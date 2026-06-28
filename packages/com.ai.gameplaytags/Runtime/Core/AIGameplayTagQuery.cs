using System;

namespace AI.GameplayTags
{
    public sealed class AIGameplayTagQuery
    {
        public AIGameplayTagQuery(AIGameplayTag[] all = null, AIGameplayTag[] any = null, AIGameplayTag[] none = null)
        {
            All = all ?? Array.Empty<AIGameplayTag>();
            Any = any ?? Array.Empty<AIGameplayTag>();
            None = none ?? Array.Empty<AIGameplayTag>();
        }

        public AIGameplayTag[] All { get; }

        public AIGameplayTag[] Any { get; }

        public AIGameplayTag[] None { get; }

        public bool Matches(AIGameplayTagContainer container, AIGameplayTagRegistry registry)
        {
            if (container == null || registry == null)
            {
                return false;
            }

            for (int index = 0; index < All.Length; index++)
            {
                if (!container.MatchesTag(All[index], registry))
                {
                    return false;
                }
            }

            if (Any.Length > 0)
            {
                bool anyMatched = false;
                for (int index = 0; index < Any.Length; index++)
                {
                    if (container.MatchesTag(Any[index], registry))
                    {
                        anyMatched = true;
                        break;
                    }
                }

                if (!anyMatched)
                {
                    return false;
                }
            }

            for (int index = 0; index < None.Length; index++)
            {
                if (container.MatchesTag(None[index], registry))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
