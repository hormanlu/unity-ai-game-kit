using AI.Framework.GameplayTags;
using AI.GameplayTags;
using NUnit.Framework;

namespace AI.Framework.Tests
{
    public sealed class AIFrameworkGameplayTagEventTests
    {
        [Test]
        public void GameplayTagEvents_CarryOwnerAndTag()
        {
            var tag = new AIGameplayTag(11);

            var addedEvent = new GameplayTagAddedEvent(1001, tag);
            var removedEvent = new GameplayTagRemovedEvent(1001, tag);

            Assert.AreEqual(1001, addedEvent.OwnerId);
            Assert.AreEqual(tag, addedEvent.Tag);
            Assert.AreEqual(1001, removedEvent.OwnerId);
            Assert.AreEqual(tag, removedEvent.Tag);
        }
    }
}
