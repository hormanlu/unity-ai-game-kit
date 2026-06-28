using AI.GameplayTags;

namespace AI.Framework.GameplayTags
{
    public readonly struct GameplayTagAddedEvent
    {
        public GameplayTagAddedEvent(int ownerId, AIGameplayTag tag)
        {
            OwnerId = ownerId;
            Tag = tag;
        }

        public int OwnerId { get; }

        public AIGameplayTag Tag { get; }
    }

    public readonly struct GameplayTagRemovedEvent
    {
        public GameplayTagRemovedEvent(int ownerId, AIGameplayTag tag)
        {
            OwnerId = ownerId;
            Tag = tag;
        }

        public int OwnerId { get; }

        public AIGameplayTag Tag { get; }
    }
}
