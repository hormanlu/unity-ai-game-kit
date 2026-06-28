using NUnit.Framework;
using AI.GameplayTags;

namespace AI.GameplayAbility.Tests
{
    public class AbilitySystemTests
    {
        private static AbilitySystem CreateUnit(int id, int hp = 100, int atk = 30)
        {
            AbilitySystem sys = new AbilitySystem(id);
            sys.AttributeSet.Define(CommonAttributeIds.Hp, new Attribute(hp, 0, 9999));
            sys.AttributeSet.Define(CommonAttributeIds.HpMax, new Attribute(hp, 1, 9999));
            sys.AttributeSet.Define(CommonAttributeIds.Atk, new Attribute(atk));
            sys.AttributeSet.Define(CommonAttributeIds.UltimateCharge, new Attribute(0, 0, 100));
            return sys;
        }

        [Test]
        public void ApplyGameplayEffect_Instant_writes_to_Base()
        {
            AbilitySystem unit = CreateUnit(1, hp: 100);

            // 模拟造成 30 点伤害：Hp -30
            GameplayEffect dmg = new GameplayEffect(
                new EffectId(101),
                EffectDurationKind.Instant,
                0,
                new[] { new Modifier(CommonAttributeIds.Hp, ModifierOp.Add, -30) });

            unit.ApplyGameplayEffect(dmg, null);
            Assert.AreEqual(70, unit.AttributeSet.GetBase(CommonAttributeIds.Hp));
            Assert.AreEqual(70, unit.AttributeSet.GetCurrent(CommonAttributeIds.Hp));
        }

        [Test]
        public void ApplyGameplayEffect_Duration_only_modifies_Current_until_expired()
        {
            AbilitySystem unit = CreateUnit(1, atk: 100);

            // 持续 2 回合的 +50% 攻击
            GameplayEffect buff = new GameplayEffect(
                new EffectId(202),
                EffectDurationKind.Duration,
                2,
                new[] { new Modifier(CommonAttributeIds.Atk, ModifierOp.MultiplyPercent, 50) });

            unit.ApplyGameplayEffect(buff, null);
            Assert.AreEqual(150, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk));
            Assert.AreEqual(100, unit.AttributeSet.GetBase(CommonAttributeIds.Atk), "Duration GE 不写 Base");

            unit.TickTurn();
            Assert.AreEqual(150, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk), "第 1 回合仍生效");

            unit.TickTurn();
            Assert.AreEqual(100, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk), "第 2 回合后到期");
        }

        [Test]
        public void TryActivateAbility_consumes_UltimateCharge_and_starts_cooldown()
        {
            AbilitySystem unit = CreateUnit(1);
            unit.AttributeSet.SetBase(CommonAttributeIds.UltimateCharge, 50);

            GameplayEffect dummy = new GameplayEffect(new EffectId(301), EffectDurationKind.Instant, 0);
            GenericAbility ult = new GenericAbility(
                new AbilityId(11),
                AbilityKind.Active,
                effectsOnSelf: new[] { dummy },
                costUltimateCharge: 30,
                cooldownTurns: 3);

            unit.GrantAbility(ult);

            bool ok = unit.TryActivateAbility(new AbilityId(11), new AbilityContext());
            Assert.IsTrue(ok);
            Assert.AreEqual(20, unit.AttributeSet.GetCurrent(CommonAttributeIds.UltimateCharge));
            Assert.IsTrue(unit.IsOnCooldown(new AbilityId(11)));
            Assert.AreEqual(3, unit.GetCooldownRemaining(new AbilityId(11)));

            // 第二次触发应失败：冷却中
            bool again = unit.TryActivateAbility(new AbilityId(11), new AbilityContext());
            Assert.IsFalse(again);
        }

        [Test]
        public void TryActivateAbility_fails_when_charge_insufficient()
        {
            AbilitySystem unit = CreateUnit(1);
            unit.AttributeSet.SetBase(CommonAttributeIds.UltimateCharge, 10);

            GenericAbility ult = new GenericAbility(
                new AbilityId(11),
                AbilityKind.Active,
                costUltimateCharge: 30);
            unit.GrantAbility(ult);

            Assert.IsFalse(unit.TryActivateAbility(new AbilityId(11), new AbilityContext()));
            Assert.AreEqual(10, unit.AttributeSet.GetCurrent(CommonAttributeIds.UltimateCharge));
        }

        [Test]
        public void Cooldown_decrements_on_TickTurn()
        {
            AbilitySystem unit = CreateUnit(1);
            GenericAbility ab = new GenericAbility(new AbilityId(7), AbilityKind.Active, cooldownTurns: 2);
            unit.GrantAbility(ab);
            unit.TryActivateAbility(new AbilityId(7), new AbilityContext());
            Assert.AreEqual(2, unit.GetCooldownRemaining(new AbilityId(7)));
            unit.TickTurn();
            Assert.AreEqual(1, unit.GetCooldownRemaining(new AbilityId(7)));
            unit.TickTurn();
            Assert.IsFalse(unit.IsOnCooldown(new AbilityId(7)));
        }

        [Test]
        public void IsAlive_reflects_Hp_zero()
        {
            AbilitySystem unit = CreateUnit(1, hp: 50);
            Assert.IsTrue(unit.IsAlive);

            GameplayEffect lethal = new GameplayEffect(
                new EffectId(999),
                EffectDurationKind.Instant,
                0,
                new[] { new Modifier(CommonAttributeIds.Hp, ModifierOp.Add, -100) });
            unit.ApplyGameplayEffect(lethal, null);

            Assert.AreEqual(0, unit.AttributeSet.GetCurrent(CommonAttributeIds.Hp));
            Assert.IsFalse(unit.IsAlive);
        }

        [Test]
        public void GrantedTags_and_RemovedTags_are_applied()
        {
            AbilitySystem unit = CreateUnit(1);
            AIGameplayTag stunTag = new AIGameplayTag(42);

            GameplayEffect stun = new GameplayEffect(
                new EffectId(501),
                EffectDurationKind.Duration,
                1,
                grantedTags: new[] { stunTag });

            unit.ApplyGameplayEffect(stun, null);
            Assert.IsTrue(unit.Tags.HasTagExact(stunTag));
        }

        [Test]
        public void Stacking_AggregateByEffectId_increments_StackCount_and_refreshes_duration()
        {
            // 同 EffectId 多次 Apply → 单实例 StackCount+1，刷新 RemainingTurns
            AbilitySystem unit = CreateUnit(1, atk: 100);

            GameplayEffect bleed = new GameplayEffect(
                new EffectId(701),
                EffectDurationKind.Duration,
                3,
                new[] { new Modifier(CommonAttributeIds.Atk, ModifierOp.Add, 10) },
                stacking: StackingPolicy.AggregateByEffectId,
                maxStacks: 5);

            unit.ApplyGameplayEffect(bleed, null);
            Assert.AreEqual(1, unit.ActiveEffects.Count);
            Assert.AreEqual(110, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk));

            unit.TickTurn(); // RemainingTurns = 2
            Assert.AreEqual(2, unit.ActiveEffects[0].RemainingTurns);

            // 再叠 2 层
            unit.ApplyGameplayEffect(bleed, null);
            unit.ApplyGameplayEffect(bleed, null);
            Assert.AreEqual(1, unit.ActiveEffects.Count, "AggregateByEffectId 应聚合到单实例");
            Assert.AreEqual(3, unit.ActiveEffects[0].StackCount);
            Assert.AreEqual(3, unit.ActiveEffects[0].RemainingTurns, "再次 Apply 应刷新到 def.DurationTurns");
            Assert.AreEqual(130, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk), "+10 × 3 stacks = +30");
        }

        [Test]
        public void Stacking_caps_at_MaxStacks()
        {
            AbilitySystem unit = CreateUnit(1, atk: 100);

            GameplayEffect ge = new GameplayEffect(
                new EffectId(702),
                EffectDurationKind.Infinite,
                0,
                new[] { new Modifier(CommonAttributeIds.Atk, ModifierOp.Add, 5) },
                stacking: StackingPolicy.AggregateByEffectId,
                maxStacks: 2);

            for (int i = 0; i < 10; i++)
            {
                unit.ApplyGameplayEffect(ge, null);
            }
            Assert.AreEqual(1, unit.ActiveEffects.Count);
            Assert.AreEqual(2, unit.ActiveEffects[0].StackCount, "封顶到 MaxStacks=2");
            Assert.AreEqual(110, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk));
        }

        [Test]
        public void Periodic_GE_applies_modifiers_each_period_via_TickTurn()
        {
            // 中毒 DOT，每 1 回合扣 10 hp，持续 3 回合
            AbilitySystem unit = CreateUnit(1, hp: 100);

            GameplayEffect poison = new GameplayEffect(
                new EffectId(801),
                EffectDurationKind.Duration,
                3,
                periodTurns: 1,
                periodicModifiers: new[] { new Modifier(CommonAttributeIds.Hp, ModifierOp.Add, -10) });

            unit.ApplyGameplayEffect(poison, null);
            Assert.AreEqual(100, unit.AttributeSet.GetBase(CommonAttributeIds.Hp), "Apply 时不立即触发 periodic");

            unit.TickTurn(); // 触发一次 -10
            Assert.AreEqual(90, unit.AttributeSet.GetBase(CommonAttributeIds.Hp));

            unit.TickTurn();
            Assert.AreEqual(80, unit.AttributeSet.GetBase(CommonAttributeIds.Hp));

            unit.TickTurn(); // 第 3 次 tick：触发 → 70，然后 RemainingTurns 减到 0 过期
            Assert.AreEqual(70, unit.AttributeSet.GetBase(CommonAttributeIds.Hp));
            Assert.AreEqual(0, unit.ActiveEffects.Count, "Duration=3 → 第 3 次 Tick 后过期");

            unit.TickTurn(); // 已过期，不再扣
            Assert.AreEqual(70, unit.AttributeSet.GetBase(CommonAttributeIds.Hp));
        }
    }
}
