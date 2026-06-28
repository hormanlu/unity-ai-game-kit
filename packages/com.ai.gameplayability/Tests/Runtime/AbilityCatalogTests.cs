using System.Collections.Generic;
using AI.GameplayTags;
using NUnit.Framework;

namespace AI.GameplayAbility.Tests
{
    public class AbilityCatalogTests
    {
        private sealed class FakeAbility : GameplayAbility
        {
            public FakeAbility(int id) : base(new AbilityId(id), AbilityKind.Active) { }
            public override bool CanActivate(AbilityContext ctx) => true;
            public override void Activate(AbilityContext ctx) { }
        }

        [Test]
        public void Register_then_TryGetId_returns_true()
        {
            AbilityCatalog catalog = new AbilityCatalog();
            catalog.Register("ability.zhao_yun.dash", new AbilityId(1001), () => new FakeAbility(1001));

            Assert.IsTrue(catalog.TryGetId("ability.zhao_yun.dash", out AbilityId id));
            Assert.AreEqual(1001, id.Id);
        }

        [Test]
        public void TryGetPath_round_trip()
        {
            AbilityCatalog catalog = new AbilityCatalog();
            catalog.Register("ability.boss.summon", new AbilityId(2002), () => new FakeAbility(2002));

            Assert.IsTrue(catalog.TryGetPath(new AbilityId(2002), out string path));
            Assert.AreEqual("ability.boss.summon", path);
        }

        [Test]
        public void Create_returns_new_instance_each_call()
        {
            AbilityCatalog catalog = new AbilityCatalog();
            catalog.Register("ability.test", new AbilityId(3003), () => new FakeAbility(3003));

            GameplayAbility a = catalog.Create("ability.test");
            GameplayAbility b = catalog.Create("ability.test");
            Assert.IsNotNull(a);
            Assert.IsNotNull(b);
            Assert.AreNotSame(a, b);
            Assert.AreEqual(a.Id, b.Id);
        }

        [Test]
        public void GrantAll_skips_unknown_paths_and_duplicates()
        {
            AbilityCatalog catalog = new AbilityCatalog();
            catalog.Register("ability.a", new AbilityId(11), () => new FakeAbility(11));
            catalog.Register("ability.b", new AbilityId(12), () => new FakeAbility(12));

            AbilitySystem sys = new AbilitySystem(1);
            int granted = catalog.GrantAll(sys, new List<string> { "ability.a", "ability.unknown", "ability.b", "ability.a" });

            Assert.AreEqual(2, granted);
            Assert.IsNotNull(sys.FindAbility(new AbilityId(11)));
            Assert.IsNotNull(sys.FindAbility(new AbilityId(12)));
        }

        [Test]
        public void Unknown_path_returns_invalid_id()
        {
            AbilityCatalog catalog = new AbilityCatalog();
            Assert.IsFalse(catalog.TryGetId("ability.never_registered", out AbilityId id));
            Assert.AreEqual(0, id.Id);
        }
    }
}
