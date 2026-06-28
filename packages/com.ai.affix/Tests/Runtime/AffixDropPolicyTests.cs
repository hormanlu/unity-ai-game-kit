using NUnit.Framework;
using AI.Affix;

namespace AI.Affix.Tests
{
    /// <summary>
    /// AffixDropPolicy 行为验证：基础权重 / 等级偏移 / 保底 / 硬防呆 / 决定性。
    /// 详见 Docs/Technical/Framework/AffixSystem.md §11+。
    /// </summary>
    public class AffixDropPolicyTests
    {
        [Test]
        public void RollQuality_BaseDistribution_GreenDominates()
        {
            // 默认权重 Green=600 / Blue=300 / Purple=80 / Orange=20，level=0 不偏移；
            // 5000 抽样 Green 占比应近 60%（[0.55, 0.65]，宽松 ≤5pp）。
            AffixDropPolicy policy = new AffixDropPolicy();
            AffixDropState state = AffixDropState.New;

            int green = 0;
            int total = 0;
            const int trials = 5000;
            for (int i = 0; i < trials; i++)
            {
                AffixQuality q = policy.RollQuality(level: 0, seed: i + 1, ref state);
                total++;
                if (q == AffixQuality.Green) green++;
            }

            double ratio = (double)green / total;
            Assert.That(ratio, Is.InRange(0.55, 0.65), $"Green 占比={ratio:P3}");
        }

        [Test]
        public void ComputeWeights_LevelShift_FlowsLowerToHigher()
        {
            AffixDropPolicy policy = new AffixDropPolicy
            {
                LevelStep = 5,
                LevelShiftPerStep = 50
            };

            int[] w0 = policy.ComputeWeights(level: 0);
            int[] w20 = policy.ComputeWeights(level: 20); // steps=4，shift=200

            // Common 没有基础权重，所以 Green 应被向上偏移到 Blue / Purple / Orange。
            Assert.Less(w20[(int)AffixQuality.Green], w0[(int)AffixQuality.Green],
                $"Green w0={w0[(int)AffixQuality.Green]} w20={w20[(int)AffixQuality.Green]}");
            Assert.Greater(w20[(int)AffixQuality.Orange], w0[(int)AffixQuality.Orange],
                $"Orange w0={w0[(int)AffixQuality.Orange]} w20={w20[(int)AffixQuality.Orange]}");
        }

        [Test]
        public void RollQuality_PityWindow_ForcesAboveFloor()
        {
            // 把权重压成几乎全 Green，让 PityWindow 必触发。
            AffixDropPolicy policy = new AffixDropPolicy
            {
                WeightCommon = 0,
                WeightGreen = 10000,
                WeightBlue = 1,
                WeightPurple = 0,
                WeightOrange = 0,
                LevelStep = 0,
                LevelShiftPerStep = 0,
                PityWindow = 3,
                PityFloor = AffixQuality.Green
            };
            AffixDropState state = AffixDropState.New;

            // 强制让前两次都不超过 PityFloor（Green）；第 3 次必须 > Green。
            // 因为 RollsSinceFloor 累计到 3-1=2 时下次进入保底逻辑，floor 及以下权重清零。
            AffixQuality q1 = policy.RollQuality(level: 0, seed: 100, ref state);
            AffixQuality q2 = policy.RollQuality(level: 0, seed: 200, ref state);
            AffixQuality q3 = policy.RollQuality(level: 0, seed: 300, ref state);

            // 第 3 次应该 > Green
            Assert.Greater((int)q3, (int)AffixQuality.Green,
                $"q1={q1} q2={q2} q3={q3} 保底未触发");
        }

        [Test]
        public void RollQuality_TotalWeightZero_FallsBackToCommon()
        {
            AffixDropPolicy policy = new AffixDropPolicy
            {
                WeightCommon = 0,
                WeightGreen = 0,
                WeightBlue = 0,
                WeightPurple = 0,
                WeightOrange = 0
            };
            AffixDropState state = AffixDropState.New;
            AffixQuality q = policy.RollQuality(level: 0, seed: 1, ref state);
            Assert.AreEqual(AffixQuality.Common, q);
        }

        [Test]
        public void RollQuality_DeterministicBySeed()
        {
            AffixDropPolicy policy = new AffixDropPolicy();
            AffixDropState s1 = AffixDropState.New;
            AffixDropState s2 = AffixDropState.New;

            for (int i = 0; i < 50; i++)
            {
                AffixQuality a = policy.RollQuality(level: 10, seed: i, ref s1);
                AffixQuality b = policy.RollQuality(level: 10, seed: i, ref s2);
                Assert.AreEqual(a, b, $"seed={i} 不一致：{a} vs {b}");
            }
        }
    }
}
