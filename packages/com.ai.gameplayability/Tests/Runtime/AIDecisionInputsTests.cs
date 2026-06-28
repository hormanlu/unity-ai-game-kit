using System.Collections.Generic;
using NUnit.Framework;

namespace AI.GameplayAbility.Tests
{
    /// <summary>
    /// AI 接入槽位契约测试。
    /// 这些断言把"槽位是预留给 AI 层的、不影响 Ability 路径"这件事钉死。
    /// </summary>
    public class AIDecisionInputsTests
    {
        [Test]
        public void AbilityContext_AI_defaults_to_null()
        {
            AbilityContext ctx = new AbilityContext();
            Assert.IsNull(ctx.AI);
        }

        [Test]
        public void AIDecisionInputs_can_carry_score_vector_and_why_trace()
        {
            AIDecisionInputs ai = new AIDecisionInputs
            {
                Source = "score",
                ScoreVector = new Dictionary<string, int>
                {
                    { "kill_priority", 80 },
                    { "tempo", 35 },
                },
                WhyTrace = new List<string>
                {
                    "step 1: pick highest kill_priority target",
                    "step 2: dash through aligned shield wall",
                },
                IntentTag = "burst_open",
            };

            AbilityContext ctx = new AbilityContext { AI = ai };

            Assert.AreEqual("score", ctx.AI.Source);
            Assert.AreEqual(2, ctx.AI.ScoreVector.Count);
            Assert.AreEqual(80, ctx.AI.ScoreVector["kill_priority"]);
            Assert.AreEqual(2, ctx.AI.WhyTrace.Count);
            Assert.AreEqual("burst_open", ctx.AI.IntentTag);
        }

        [Test]
        public void AbilityContext_AI_does_not_affect_TryActivate_path()
        {
            // AI 槽位有/无值都不应影响 Ability 激活逻辑。
            AbilitySystem caster = new AbilitySystem(1);
            caster.AttributeSet.Define(CommonAttributeIds.UltimateCharge, new Attribute(0, 0, 100));

            // 一个不消耗大招槽 / 无 cooldown 的 dummy ability
            GameplayAbility dummy = new GenericAbility(
                new AbilityId(9001),
                AbilityKind.Active);
            caster.GrantAbility(dummy);

            AbilityContext ctxNoAI = new AbilityContext { Caster = caster };
            AbilityContext ctxWithAI = new AbilityContext
            {
                Caster = caster,
                AI = new AIDecisionInputs { Source = "rule" },
            };

            Assert.IsTrue(caster.TryActivateAbility(new AbilityId(9001), ctxNoAI));
            Assert.IsTrue(caster.TryActivateAbility(new AbilityId(9001), ctxWithAI));
        }
    }
}
