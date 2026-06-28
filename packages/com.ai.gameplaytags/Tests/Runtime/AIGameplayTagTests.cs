using AI.GameplayTags.Definitions;
using NUnit.Framework;

namespace AI.GameplayTags.Tests
{
    public sealed class AIGameplayTagTests
    {
        [Test]
        public void RegisterDefaults_CreatesParentTags()
        {
            AIGameplayTagRegistry registry = CreateRegistry();

            AIGameplayTag faction = registry.GetRequiredTag("Faction");
            AIGameplayTag shu = registry.GetRequiredTag("Faction.Shu");

            Assert.IsTrue(faction.IsValid);
            Assert.IsTrue(shu.IsValid);
            Assert.AreEqual(faction, registry.GetParent(shu));
        }

        [Test]
        public void MatchesTag_SupportsHierarchy()
        {
            AIGameplayTagRegistry registry = CreateRegistry();
            AIGameplayTag faction = registry.GetRequiredTag("Faction");
            AIGameplayTag shu = registry.GetRequiredTag("Faction.Shu");

            Assert.IsTrue(registry.MatchesTag(shu, faction));
            Assert.IsTrue(registry.MatchesTag(shu, shu));
            Assert.IsFalse(registry.MatchesTag(faction, shu));
        }

        [Test]
        public void Container_PreventsDuplicateTags()
        {
            AIGameplayTagRegistry registry = CreateRegistry();
            AIGameplayTag shu = registry.GetRequiredTag("Faction.Shu");
            var container = new AIGameplayTagContainer();

            Assert.IsTrue(container.AddTag(shu));
            Assert.IsFalse(container.AddTag(shu));
            Assert.AreEqual(1, container.Count);
        }

        [Test]
        public void Container_HasTagSupportsHierarchyWithRegistry()
        {
            AIGameplayTagRegistry registry = CreateRegistry();
            AIGameplayTag faction = registry.GetRequiredTag("Faction");
            AIGameplayTag shu = registry.GetRequiredTag("Faction.Shu");
            var container = new AIGameplayTagContainer();
            container.AddTag(shu);

            Assert.IsTrue(container.HasTag(faction, registry));
            Assert.IsTrue(container.HasTagExact(shu));
            Assert.IsFalse(container.HasTagExact(faction));
        }

        [Test]
        public void Query_EvaluatesAllAnyNone()
        {
            AIGameplayTagRegistry registry = CreateRegistry();
            AIGameplayTag faction = registry.GetRequiredTag("Faction");
            AIGameplayTag alive = registry.GetRequiredTag("State.Battle.Alive");
            AIGameplayTag stunned = registry.GetRequiredTag("State.Control.Stunned");
            AIGameplayTag shu = registry.GetRequiredTag("Faction.Shu");
            var container = new AIGameplayTagContainer();
            container.AddTag(shu);
            container.AddTag(alive);

            var query = new AIGameplayTagQuery(
                all: new[] { alive },
                any: new[] { faction },
                none: new[] { stunned });

            Assert.IsTrue(container.MatchesQuery(query, registry));
        }

        private static AIGameplayTagRegistry CreateRegistry()
        {
            var registry = new AIGameplayTagRegistry();
            registry.RegisterDefaults(AIGameplayTagDefaults.Definitions);
            return registry;
        }
    }
}
