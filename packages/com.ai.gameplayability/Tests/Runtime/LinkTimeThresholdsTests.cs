using NUnit.Framework;

namespace AI.GameplayAbility.Tests
{
    /// <summary>
    /// 林克时间阈值表测试。
    ///
    /// 这个测试承担「契约锁」职责：
    /// - 一旦阈值被悄悄改了，测试会立刻红，提醒同步更新
    ///   Docs/Design/Systems/心流与打击感.md §2、§11 阈值表与Sample Hero"多段穿透"案例。
    /// - ResolveLevelByChain 的边界值在这里强约束（陷阱在 L1=3 / L2=5 / L3=8）。
    /// </summary>
    public class LinkTimeThresholdsTests
    {
        [Test]
        public void Thresholds_match_design_doc_chain_3_5_8()
        {
            Assert.AreEqual(3, LinkTimeThresholds.ChainThresholdL1);
            Assert.AreEqual(5, LinkTimeThresholds.ChainThresholdL2);
            Assert.AreEqual(8, LinkTimeThresholds.ChainThresholdL3);
        }

        [Test]
        public void TotalBudget_match_design_doc_8000ms()
        {
            Assert.AreEqual(8000, LinkTimeThresholds.TotalBudgetMs);
        }

        [Test]
        public void ResolveLevelByChain_picks_highest_level_that_passes()
        {
            Assert.AreEqual(LinkTimeLevel.L0, LinkTimeThresholds.ResolveLevelByChain(0));
            Assert.AreEqual(LinkTimeLevel.L0, LinkTimeThresholds.ResolveLevelByChain(2));
            Assert.AreEqual(LinkTimeLevel.L1, LinkTimeThresholds.ResolveLevelByChain(3));
            Assert.AreEqual(LinkTimeLevel.L1, LinkTimeThresholds.ResolveLevelByChain(4));
            Assert.AreEqual(LinkTimeLevel.L2, LinkTimeThresholds.ResolveLevelByChain(5));
            Assert.AreEqual(LinkTimeLevel.L2, LinkTimeThresholds.ResolveLevelByChain(7));
            Assert.AreEqual(LinkTimeLevel.L3, LinkTimeThresholds.ResolveLevelByChain(8));
            Assert.AreEqual(LinkTimeLevel.L3, LinkTimeThresholds.ResolveLevelByChain(99));
        }

        [Test]
        public void GetDurationMsRange_returns_documented_intervals()
        {
            int min, max;

            LinkTimeThresholds.GetDurationMsRange(LinkTimeLevel.L0, out min, out max);
            Assert.AreEqual((0, 0), (min, max));

            LinkTimeThresholds.GetDurationMsRange(LinkTimeLevel.L1, out min, out max);
            Assert.AreEqual((250, 400), (min, max));

            LinkTimeThresholds.GetDurationMsRange(LinkTimeLevel.L2, out min, out max);
            Assert.AreEqual((600, 900), (min, max));

            LinkTimeThresholds.GetDurationMsRange(LinkTimeLevel.L3, out min, out max);
            Assert.AreEqual((1200, 2000), (min, max));
        }

        [Test]
        public void Sample_dash_alias_matches_central_threshold()
        {
            // Sample Hero Demo 中的 LinkTimeL2_ChainThreshold 必须等于配表 L2 阈值，
            // 防止后续手动改一边漏改另一边。
            Assert.AreEqual(
                LinkTimeThresholds.ChainThresholdL2,
                AI.GameplayAbility.Examples.SampleDashAbility.LinkTimeL2_ChainThreshold);
        }
    }
}
