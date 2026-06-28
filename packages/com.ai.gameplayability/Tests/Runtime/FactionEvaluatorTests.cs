using System.Collections.Generic;
using NUnit.Framework;

namespace AI.GameplayAbility.Tests
{
    /// <summary>
    /// L2 评估器骨架契约测试。锁定纯函数语义、整数化、可组合性。
    /// 这里不写真实业务评估器，只用 fake 实现验证骨架不变量。
    /// </summary>
    public class FactionEvaluatorTests
    {
        private sealed class FakeConstantEvaluator : IFactionEvaluator
        {
            private readonly int m_score;
            public FakeConstantEvaluator(string name, int score)
            {
                Name = name;
                m_score = score;
            }
            public string Name { get; }
            public int Score(EvaluationCandidate candidate, EvaluationState state, IDictionary<string, int> vector)
            {
                vector[Name] = m_score;
                return m_score;
            }
        }

        private static EvaluationCandidate MakeCandidate()
        {
            AbilitySystem caster = new AbilitySystem(1);
            AbilitySystem target = new AbilitySystem(2);
            return new EvaluationCandidate(caster, target, new AbilityId(99));
        }

        [Test]
        public void Aggregator_sums_child_scores_and_writes_total_key()
        {
            FactionEvaluatorAggregator agg = new FactionEvaluatorAggregator();
            agg.Register(new FakeConstantEvaluator("damage", 30));
            agg.Register(new FakeConstantEvaluator("threat", 12));

            Dictionary<string, int> v = new Dictionary<string, int>();
            int total = agg.Score(MakeCandidate(), new EvaluationState(), v);

            Assert.AreEqual(42, total);
            Assert.AreEqual(30, v["damage"]);
            Assert.AreEqual(12, v["threat"]);
            Assert.AreEqual(42, v["total"]);
        }

        [Test]
        public void Aggregator_with_no_evaluators_returns_zero()
        {
            FactionEvaluatorAggregator agg = new FactionEvaluatorAggregator();
            Dictionary<string, int> v = new Dictionary<string, int>();
            int total = agg.Score(MakeCandidate(), new EvaluationState(), v);

            Assert.AreEqual(0, total);
            Assert.AreEqual(0, v["total"]);
        }

        [Test]
        public void Pure_function_property_same_input_yields_same_output()
        {
            FactionEvaluatorAggregator agg = new FactionEvaluatorAggregator();
            agg.Register(new FakeConstantEvaluator("damage", 25));
            agg.Register(new FakeConstantEvaluator("threat", 7));

            EvaluationCandidate c = MakeCandidate();
            EvaluationState s = new EvaluationState { TurnIndex = 3, CurrentChainCount = 2 };

            Dictionary<string, int> v1 = new Dictionary<string, int>();
            Dictionary<string, int> v2 = new Dictionary<string, int>();
            int t1 = agg.Score(c, s, v1);
            int t2 = agg.Score(c, s, v2);

            Assert.AreEqual(t1, t2);
            Assert.AreEqual(v1["total"], v2["total"]);
            Assert.AreEqual(v1["damage"], v2["damage"]);
        }

        [Test]
        public void Score_can_be_dropped_into_AbilityContext_AI_slot()
        {
            // 契约：Aggregator 产出的 vector 直接装进 AbilityContext.AI.ScoreVector。
            FactionEvaluatorAggregator agg = new FactionEvaluatorAggregator();
            agg.Register(new FakeConstantEvaluator("damage", 50));

            Dictionary<string, int> vector = new Dictionary<string, int>();
            agg.Score(MakeCandidate(), new EvaluationState(), vector);

            AbilityContext ctx = new AbilityContext
            {
                AI = new AIDecisionInputs
                {
                    Source = "score",
                    ScoreVector = vector,
                    WhyTrace = new List<string> { "damage=50" },
                }
            };

            Assert.AreEqual(50, ctx.AI.ScoreVector["damage"]);
            Assert.AreEqual(50, ctx.AI.ScoreVector["total"]);
            Assert.AreEqual("score", ctx.AI.Source);
        }
    }
}
