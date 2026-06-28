using NUnit.Framework;

namespace AI.GameplayAbility.Tests
{
    /// <summary>
    /// EnemyHeroAbility 抽象骨架契约测试。验证阶段切换 hook 的行为。
    /// </summary>
    public class EnemyHeroAbilityTests
    {
        private sealed class FakeBoss : EnemyHeroAbility
        {
            public int OnPhaseEnteredCallCount;
            public int LastEnteredPhase = -1;

            public FakeBoss() : base(new AbilityId(7001), AbilityKind.Active) { }

            public override bool CanActivate(AbilityContext ctx) => true;
            public override void Activate(AbilityContext ctx) { }

            public override bool ShouldEnterPhase(AbilityContext ctx, int candidatePhase)
            {
                // 简单规则：Caster.Hp 当前值 <= 50 时进入 phase 1，<=20 时 phase 2。
                if (ctx?.Caster == null) return false;
                int hp = ctx.Caster.AttributeSet.Has(CommonAttributeIds.Hp)
                    ? ctx.Caster.AttributeSet.GetCurrent(CommonAttributeIds.Hp) : 100;
                if (candidatePhase == 1 && hp <= 50) return true;
                if (candidatePhase == 2 && hp <= 20) return true;
                return false;
            }

            public override void OnPhaseEntered(AbilityContext ctx, int newPhase)
            {
                OnPhaseEnteredCallCount++;
                LastEnteredPhase = newPhase;
            }

            public bool TryActivate(AbilityContext ctx)
            {
                EvaluatePhaseTransition(ctx);
                return true;
            }
        }

        private static AbilityContext MakeCtx(int hp)
        {
            AbilitySystem caster = new AbilitySystem(1);
            caster.AttributeSet.Define(CommonAttributeIds.Hp, new Attribute(hp, 0, 9999));
            return new AbilityContext { Caster = caster };
        }

        [Test]
        public void Default_phase_is_zero()
        {
            FakeBoss boss = new FakeBoss();
            Assert.AreEqual(0, boss.CurrentPhase);
        }

        [Test]
        public void ShouldEnterPhase_returns_false_then_phase_stays_zero()
        {
            FakeBoss boss = new FakeBoss();
            boss.TryActivate(MakeCtx(80));
            Assert.AreEqual(0, boss.CurrentPhase);
            Assert.AreEqual(0, boss.OnPhaseEnteredCallCount);
        }

        [Test]
        public void Crossing_threshold_advances_phase_and_invokes_hook()
        {
            FakeBoss boss = new FakeBoss();
            boss.TryActivate(MakeCtx(45));
            Assert.AreEqual(1, boss.CurrentPhase);
            Assert.AreEqual(1, boss.OnPhaseEnteredCallCount);
            Assert.AreEqual(1, boss.LastEnteredPhase);
        }

        [Test]
        public void Phase_does_not_skip_two_levels_in_one_call()
        {
            // 单次 EvaluatePhaseTransition 只评估 next = CurrentPhase + 1。
            // 即使 Hp 已经掉到第二阶段阈值，第一次激活只会进入 phase 1。
            FakeBoss boss = new FakeBoss();
            boss.TryActivate(MakeCtx(15));
            Assert.AreEqual(1, boss.CurrentPhase);

            // 再次激活：next=2, Hp=15 满足条件，进入 phase 2。
            boss.TryActivate(MakeCtx(15));
            Assert.AreEqual(2, boss.CurrentPhase);
            Assert.AreEqual(2, boss.OnPhaseEnteredCallCount);
        }

        [Test]
        public void GetMenaceCost_defaults_to_base_ultimate_charge()
        {
            FakeBoss boss = new FakeBoss();
            Assert.AreEqual(0, boss.GetMenaceCost(MakeCtx(100)));
        }
    }
}
