using System.Collections.Generic;
using NUnit.Framework;
using AI.Affix;

namespace AI.Affix.Tests
{
    /// <summary>
    /// AffixPoolSampler R2 行为验证。
    /// 详见 Docs/Technical/Framework/AffixSystem.md §11+。
    /// </summary>
    public class AffixPoolSamplerTests
    {
        private static AffixDef NewAffix(
            string id,
            int weight,
            string groupId = null,
            string[] mutexGroupIds = null,
            int minLevel = 0,
            int maxLevel = 0,
            AffixQuality[] quality = null,
            AffixScope scope = AffixScope.Equipment,
            AffixCategory category = AffixCategory.Offense)
        {
            return new AffixDef
            {
                AffixId = id,
                Name = id,
                Scope = scope,
                Category = category,
                Kind = AffixKind.Modifier,
                State = AffixState.Normal,
                AffixRank = 1,
                RankCap = 5,
                Weight = weight,
                AffixGroupId = groupId,
                MutexGroupIds = mutexGroupIds ?? System.Array.Empty<string>(),
                MinLevel = minLevel,
                MaxLevel = maxLevel,
                QualityWhitelist = quality ?? System.Array.Empty<AffixQuality>(),
                Effects = new List<AffixEffect>()
            };
        }

        [Test]
        public void Sample_WeightDistribution_5000_WithinFivePercent()
        {
            // 任务原文："5000 抽样分布偏差 ≤5%"。a:b 权重 90:10，5000 次独立抽样后 a 占比应在 [0.85, 0.95]。
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("a", 90));
            reg.Register(NewAffix("b", 10));
            AffixPoolSampler sampler = new AffixPoolSampler(reg);
            AffixPoolSamplerFilter filter = new AffixPoolSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment }
            };

            int aCount = 0;
            const int trials = 5000;
            for (int i = 0; i < trials; i++)
            {
                IReadOnlyList<string> picks = sampler.Sample(filter, count: 1, seed: i + 1);
                if (picks.Count > 0 && picks[0] == "a") aCount++;
            }

            double aRatio = (double)aCount / trials;
            Assert.That(aRatio, Is.InRange(0.85, 0.95),
                $"a 占比={aRatio:P3}, aCount={aCount}, trials={trials}");
        }

        [Test]
        public void Sample_QualityWhitelist_FiltersByQuality()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("g1", 10, quality: new[] { AffixQuality.Green }));
            reg.Register(NewAffix("b1", 10, quality: new[] { AffixQuality.Blue }));
            reg.Register(NewAffix("anyq", 10)); // 白名单为空 = 不约束
            AffixPoolSampler sampler = new AffixPoolSampler(reg);

            AffixPoolSamplerFilter filter = new AffixPoolSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment },
                Quality = AffixQuality.Green
            };

            IReadOnlyList<AffixDef> hits = sampler.Enumerate(filter);
            CollectionAssert.AreEquivalent(new[] { "g1", "anyq" }, Names(hits));
        }

        [Test]
        public void Sample_LevelRange_FiltersOutOfRange()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("low", 10, minLevel: 1, maxLevel: 5));
            reg.Register(NewAffix("mid", 10, minLevel: 5, maxLevel: 15));
            reg.Register(NewAffix("any", 10)); // 不约束等级
            AffixPoolSampler sampler = new AffixPoolSampler(reg);

            AffixPoolSamplerFilter filter = new AffixPoolSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment },
                Level = 10
            };

            IReadOnlyList<AffixDef> hits = sampler.Enumerate(filter);
            CollectionAssert.AreEquivalent(new[] { "mid", "any" }, Names(hits));
        }

        [Test]
        public void Sample_GroupMutex_OnlyOneFromSameGroup()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("atk_a", 50, groupId: "main_atk"));
            reg.Register(NewAffix("atk_b", 50, groupId: "main_atk"));
            reg.Register(NewAffix("def_a", 50, groupId: "main_def"));
            AffixPoolSampler sampler = new AffixPoolSampler(reg);

            AffixPoolSamplerFilter filter = new AffixPoolSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment }
            };

            // 抽 3 个：候选只有 3 条，但同 group 必须互斥 → 只能命中 2 条（main_atk 系一条 + main_def 系一条）
            IReadOnlyList<string> picks = sampler.Sample(filter, count: 3, seed: 42);
            Assert.AreEqual(2, picks.Count, $"实际命中 {picks.Count} 条：{string.Join(",", picks)}");

            // 不能同时命中 atk_a 和 atk_b
            int atkCount = 0;
            foreach (string id in picks) if (id == "atk_a" || id == "atk_b") atkCount++;
            Assert.AreEqual(1, atkCount);
        }

        [Test]
        public void Sample_MutexGroupIds_RemovesConflicting()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("a", 100, mutexGroupIds: new[] { "elemental" }));
            reg.Register(NewAffix("b", 100, mutexGroupIds: new[] { "elemental" }));
            reg.Register(NewAffix("c", 100));
            AffixPoolSampler sampler = new AffixPoolSampler(reg);

            AffixPoolSamplerFilter filter = new AffixPoolSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment }
            };

            IReadOnlyList<string> picks = sampler.Sample(filter, count: 3, seed: 7);
            // a 和 b 都标了 mutex elemental → 同时只能命中一条；c 自由
            Assert.AreEqual(2, picks.Count);
            int abCount = 0;
            foreach (string id in picks) if (id == "a" || id == "b") abCount++;
            Assert.AreEqual(1, abCount);
            CollectionAssert.Contains(picks, "c");
        }

        [Test]
        public void Sample_DisableMutex_AllowsSameGroup()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("a", 100, groupId: "g"));
            reg.Register(NewAffix("b", 100, groupId: "g"));
            AffixPoolSampler sampler = new AffixPoolSampler(reg);

            AffixPoolSamplerFilter filter = new AffixPoolSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment },
                EnforceGroupMutex = false
            };

            IReadOnlyList<string> picks = sampler.Sample(filter, count: 2, seed: 11);
            Assert.AreEqual(2, picks.Count);
            CollectionAssert.AreEquivalent(new[] { "a", "b" }, picks);
        }

        [Test]
        public void Sample_DeterministicBySeed()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("a", 50));
            reg.Register(NewAffix("b", 50));
            reg.Register(NewAffix("c", 50));
            AffixPoolSampler sampler = new AffixPoolSampler(reg);

            AffixPoolSamplerFilter filter = new AffixPoolSamplerFilter
            {
                Scopes = new[] { AffixScope.Equipment }
            };

            IReadOnlyList<string> a = sampler.Sample(filter, count: 3, seed: 12345);
            IReadOnlyList<string> b = sampler.Sample(filter, count: 3, seed: 12345);
            Assert.AreEqual(a, b);
        }

        [Test]
        public void Sample_NoMatch_ReturnsEmpty()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewAffix("a", 10));
            AffixPoolSampler sampler = new AffixPoolSampler(reg);

            AffixPoolSamplerFilter filter = new AffixPoolSamplerFilter
            {
                Scopes = new[] { AffixScope.Boss }
            };

            IReadOnlyList<string> picks = sampler.Sample(filter, count: 3, seed: 1);
            Assert.AreEqual(0, picks.Count);
        }

        private static List<string> Names(IReadOnlyList<AffixDef> defs)
        {
            List<string> ids = new List<string>(defs.Count);
            foreach (AffixDef d in defs) ids.Add(d.AffixId);
            return ids;
        }
    }
}
