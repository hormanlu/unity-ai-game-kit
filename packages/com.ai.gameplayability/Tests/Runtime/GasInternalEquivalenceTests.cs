using NUnit.Framework;

namespace AI.GameplayAbility.Tests
{
    /// <summary>
    /// GAS 等价性证明骨架。
    ///
    /// 这个测试套件锁定一类不变量：
    ///   "走 AbilitySystem.ApplyGameplayEffect 链路"
    ///   ===
    ///   "把同一组 Modifier 直接交给 AttributeSet.Recompute"
    ///
    /// 相同的 Modifier 列表，不论是经过 Duration GE 包装、还是直接 Recompute，
    /// 最终的 AttributeSet 数值视图必须完全一致。这是后续做 GAS ↔ 内核数值桥接
    /// （Phase 6: BattleUnitState ↔ AbilitySystem v0）的前置不变量。
    ///
    /// 注：当前不证明"GAS Demo === HeroActionResolver 行为"，因为两者语义层不同
    /// （GAS 是 Ability + GE 抽象，HeroActionResolver 是 swipe 决议）。
    /// 真正的"行为等价性"待 Phase 6 桥接做完后才能定义并验证。
    /// </summary>
    public class GasInternalEquivalenceTests
    {
        [Test]
        public void Duration_GE_application_yields_same_Current_as_direct_Recompute()
        {
            // 路径 A：走 AbilitySystem
            AbilitySystem unitA = new AbilitySystem(1);
            unitA.AttributeSet.Define(CommonAttributeIds.Atk, new Attribute(100));

            Modifier m1 = new Modifier(CommonAttributeIds.Atk, ModifierOp.MultiplyPercent, 20);
            Modifier m2 = new Modifier(CommonAttributeIds.Atk, ModifierOp.Add, 10);

            GameplayEffect ge = new GameplayEffect(
                new EffectId(1),
                EffectDurationKind.Duration,
                3,
                new[] { m1, m2 });
            unitA.ApplyGameplayEffect(ge, null);

            // 路径 B：直接 Recompute 同一份 Modifier 列表
            AttributeSet bareB = new AttributeSet();
            bareB.Define(CommonAttributeIds.Atk, new Attribute(100));
            bareB.Recompute(new[] { m1, m2 });

            Assert.AreEqual(
                bareB.GetCurrent(CommonAttributeIds.Atk),
                unitA.AttributeSet.GetCurrent(CommonAttributeIds.Atk),
                "GAS 链路与裸 Recompute 在同一组 Modifier 下应得相同 Current");

            // 双侧 Base 都不变
            Assert.AreEqual(100, unitA.AttributeSet.GetBase(CommonAttributeIds.Atk));
            Assert.AreEqual(100, bareB.GetBase(CommonAttributeIds.Atk));
        }

        [Test]
        public void Stacking_multiple_Duration_GEs_equals_concatenated_Modifier_list()
        {
            // 路径 A：依次叠加两条 Duration GE
            AbilitySystem unitA = new AbilitySystem(1);
            unitA.AttributeSet.Define(CommonAttributeIds.Atk, new Attribute(100));

            GameplayEffect buffA = new GameplayEffect(
                new EffectId(1), EffectDurationKind.Duration, 3,
                new[] { new Modifier(CommonAttributeIds.Atk, ModifierOp.MultiplyPercent, 20) });
            GameplayEffect buffB = new GameplayEffect(
                new EffectId(2), EffectDurationKind.Duration, 3,
                new[] { new Modifier(CommonAttributeIds.Atk, ModifierOp.MultiplyPercent, 30) });

            unitA.ApplyGameplayEffect(buffA, null);
            unitA.ApplyGameplayEffect(buffB, null);

            // 路径 B：把所有 Modifier 拼成一个列表，按 GE 注册顺序排
            AttributeSet bareB = new AttributeSet();
            bareB.Define(CommonAttributeIds.Atk, new Attribute(100));
            bareB.Recompute(new[]
            {
                new Modifier(CommonAttributeIds.Atk, ModifierOp.MultiplyPercent, 20),
                new Modifier(CommonAttributeIds.Atk, ModifierOp.MultiplyPercent, 30),
            });

            Assert.AreEqual(
                bareB.GetCurrent(CommonAttributeIds.Atk),
                unitA.AttributeSet.GetCurrent(CommonAttributeIds.Atk),
                "两条 Duration GE 叠加 === 拼接后 Modifier 列表");
            // 100 → 120 → 156 (链式 GAS 语义)
            Assert.AreEqual(156, unitA.AttributeSet.GetCurrent(CommonAttributeIds.Atk));
        }

        [Test]
        public void Expired_GE_returns_attribute_to_base_value()
        {
            // 关键不变量：Duration GE 过期 == 从未应用过
            AbilitySystem unit = new AbilitySystem(1);
            unit.AttributeSet.Define(CommonAttributeIds.Atk, new Attribute(100));

            GameplayEffect buff = new GameplayEffect(
                new EffectId(1), EffectDurationKind.Duration, 2,
                new[] { new Modifier(CommonAttributeIds.Atk, ModifierOp.MultiplyPercent, 50) });
            unit.ApplyGameplayEffect(buff, null);
            Assert.AreEqual(150, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk));

            unit.TickTurn(); // 第 1 回合：剩余 1 回合，仍生效
            Assert.AreEqual(150, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk));

            unit.TickTurn(); // 到期
            Assert.AreEqual(100, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk));
            Assert.AreEqual(100, unit.AttributeSet.GetBase(CommonAttributeIds.Atk));
        }
    }
}
