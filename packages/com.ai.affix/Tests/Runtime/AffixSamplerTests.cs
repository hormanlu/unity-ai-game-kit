using System.Collections.Generic;
using NUnit.Framework;
using AI.Affix;

namespace AI.Affix.Tests
{
    /// <summary>
    /// AffixSampler 行为验证。
    /// 详见 Docs/Technical/Framework/AffixSystem.md §11。
    /// </summary>
    public class AffixSamplerTests
    {
        private static AffixDef NewAffix(string id, AffixScope scope, AffixCategory category, int weight,
            AffixKind kind = AffixKind.Modifier, int affixRank = 1)
        {
            return new AffixDef
            {
                AffixId = id,
                Name = id,
                Scope = scope,
                Category = category,
                Kind = kind,
                State = AffixState.Normal,
                AffixRank = affixRank,
                RankCap = 5,
                Weight = weight,
                Effects = new List<AffixEffect>()
            };
        }

        private static AffixDefRegistry BuildRegistry()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("affix.eq.atk_1", AffixScope.Equipment, AffixCategory.Offense, 10));
            reg.Register(NewAffix("affix.eq.def_1", AffixScope.Equipment, AffixCategory.Defense, 5));
            reg.Register(NewAffix("affix.eq.mob_1", AffixScope.Equipment, AffixCategory.Mobility, 3));
            reg.Register(NewAffix("affix.hero.atk_1", AffixScope.HeroBase, AffixCategory.Offense, 7));
            reg.Register(NewAffix("affix.eq.trigger_v1", AffixScope.Equipment, AffixCategory.Offense, 5,
                kind: AffixKind.Trigger));
            reg.Register(NewAffix("affix.eq.zero_weight", AffixScope.Equipment, AffixCategory.Utility, 0));
            reg.Register(NewAffix("affix.eq.rank3", AffixScope.Equipment, AffixCategory.Offense, 4, affixRank: 3));
            return reg;
        }

        [Test]
        public void Enumerate_EquipmentScope_FiltersOutOffScopeAndKind()
        {
            AffixSampler sampler = new AffixSampler(BuildRegistry());
            AffixSamplerFilter filter = new AffixSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment }
            };

            IReadOnlyList<AffixDef> hits = sampler.Enumerate(filter);

            // 命中：atk_1 / def_1 / mob_1 / rank3（4 条 modifier+权重>0+scope=Equipment）
            // 排除：trigger_v1（kind 不符）、zero_weight（权重 0）、hero.atk_1（scope 不符）
            CollectionAssert.AreEquivalent(
                new[] { "affix.eq.atk_1", "affix.eq.def_1", "affix.eq.mob_1", "affix.eq.rank3" },
                Names(hits));
        }

        [Test]
        public void Enumerate_RankCap_FiltersHighRank()
        {
            AffixSampler sampler = new AffixSampler(BuildRegistry());
            AffixSamplerFilter filter = new AffixSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment },
                RankCap = 2
            };

            IReadOnlyList<AffixDef> hits = sampler.Enumerate(filter);

            // rank3 被剔除
            CollectionAssert.AreEquivalent(
                new[] { "affix.eq.atk_1", "affix.eq.def_1", "affix.eq.mob_1" },
                Names(hits));
        }

        [Test]
        public void Sample_DeterministicBySeed()
        {
            AffixSampler sampler = new AffixSampler(BuildRegistry());
            AffixSamplerFilter filter = new AffixSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment }
            };

            IReadOnlyList<string> a = sampler.Sample(filter, count: 3, seed: 12345);
            IReadOnlyList<string> b = sampler.Sample(filter, count: 3, seed: 12345);

            Assert.AreEqual(3, a.Count);
            Assert.AreEqual(a, b);
        }

        [Test]
        public void Sample_NoDuplicates()
        {
            AffixSampler sampler = new AffixSampler(BuildRegistry());
            AffixSamplerFilter filter = new AffixSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment }
            };

            IReadOnlyList<string> picks = sampler.Sample(filter, count: 4, seed: 7);
            HashSet<string> set = new HashSet<string>(picks);
            Assert.AreEqual(picks.Count, set.Count);
        }

        [Test]
        public void Sample_CountExceedsCandidates_ReturnsAllUnique()
        {
            AffixSampler sampler = new AffixSampler(BuildRegistry());
            AffixSamplerFilter filter = new AffixSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment },
                Categories = new[] { AffixCategory.Defense }
            };

            // 候选只有 1 个：def_1
            IReadOnlyList<string> picks = sampler.Sample(filter, count: 5, seed: 1);
            CollectionAssert.AreEqual(new[] { "affix.eq.def_1" }, picks);
        }

        [Test]
        public void Sample_WeightDistribution_Approximates()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("a", AffixScope.Equipment, AffixCategory.Offense, 90));
            reg.Register(NewAffix("b", AffixScope.Equipment, AffixCategory.Offense, 10));

            AffixSampler sampler = new AffixSampler(reg);
            AffixSamplerFilter filter = new AffixSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment }
            };

            // 抽 1 条不去重时分布应近 9:1；这里用循环模拟独立抽样（每次都是 count=1）。
            int aCount = 0;
            int bCount = 0;
            const int trials = 2000;
            for (int i = 0; i < trials; i++)
            {
                IReadOnlyList<string> picks = sampler.Sample(filter, count: 1, seed: i + 1);
                if (picks[0] == "a") aCount++;
                else bCount++;
            }

            // 目标 90:10，宽松断言到 [80%, 95%]
            double aRatio = (double)aCount / trials;
            Assert.That(aRatio, Is.InRange(0.80, 0.95), $"a 占比={aRatio:P}, aCount={aCount}, bCount={bCount}");
        }

        [Test]
        public void Sample_CountZero_ReturnsEmpty()
        {
            AffixSampler sampler = new AffixSampler(BuildRegistry());
            IReadOnlyList<string> picks = sampler.Sample(new AffixSamplerFilter(), count: 0, seed: 1);
            Assert.AreEqual(0, picks.Count);
        }

        [Test]
        public void Sample_NoMatch_ReturnsEmpty()
        {
            AffixSampler sampler = new AffixSampler(BuildRegistry());
            AffixSamplerFilter filter = new AffixSamplerFilter
            {
                Scopes = new[] { AffixScope.Boss }
            };

            IReadOnlyList<string> picks = sampler.Sample(filter, count: 3, seed: 1);
            Assert.AreEqual(0, picks.Count);
        }

        [Test]
        public void Sample_IncludeZeroWeight_OptIn()
        {
            AffixSampler sampler = new AffixSampler(BuildRegistry());
            AffixSamplerFilter filter = new AffixSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment },
                IncludeZeroWeight = true
            };

            IReadOnlyList<AffixDef> hits = sampler.Enumerate(filter);
            CollectionAssert.Contains(Names(hits), "affix.eq.zero_weight");
        }

        private static List<string> Names(IReadOnlyList<AffixDef> defs)
        {
            List<string> ids = new List<string>(defs.Count);
            foreach (AffixDef d in defs) ids.Add(d.AffixId);
            return ids;
        }
    }
}
