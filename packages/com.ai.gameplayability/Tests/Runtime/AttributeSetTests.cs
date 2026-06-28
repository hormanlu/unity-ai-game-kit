using NUnit.Framework;

namespace AI.GameplayAbility.Tests
{
    public class AttributeSetTests
    {
        private static readonly AttributeId Hp = CommonAttributeIds.Hp;
        private static readonly AttributeId Atk = CommonAttributeIds.Atk;

        [Test]
        public void Define_then_Get_returns_base_value()
        {
            AttributeSet set = new AttributeSet();
            set.Define(Hp, new Attribute(100, 0, 9999));
            Assert.AreEqual(100, set.GetBase(Hp));
            Assert.AreEqual(100, set.GetCurrent(Hp));
        }

        [Test]
        public void Recompute_with_no_modifiers_keeps_current_equal_to_base()
        {
            AttributeSet set = new AttributeSet();
            set.Define(Atk, new Attribute(50));
            set.Recompute(System.Array.Empty<Modifier>());
            Assert.AreEqual(50, set.GetCurrent(Atk));
        }

        [Test]
        public void Recompute_Add_then_MultiplyPercent_applies_in_order()
        {
            AttributeSet set = new AttributeSet();
            set.Define(Atk, new Attribute(100));

            // Base 100 + Add 50 = 150；× (100+20)/100 = 180
            Modifier add = new Modifier(Atk, ModifierOp.Add, 50);
            Modifier mult = new Modifier(Atk, ModifierOp.MultiplyPercent, 20);
            set.Recompute(new[] { add, mult });

            Assert.AreEqual(180, set.GetCurrent(Atk));
            Assert.AreEqual(100, set.GetBase(Atk), "Base 不应被修改");
        }

        [Test]
        public void Recompute_Override_takes_precedence_over_Add()
        {
            AttributeSet set = new AttributeSet();
            set.Define(Atk, new Attribute(100));

            Modifier add = new Modifier(Atk, ModifierOp.Add, 999);
            Modifier ov = new Modifier(Atk, ModifierOp.Override, 42);
            set.Recompute(new[] { add, ov });

            // Override 42 × (100+0)/100 = 42（无 Mult 修饰）
            Assert.AreEqual(42, set.GetCurrent(Atk));
        }

        [Test]
        public void Recompute_Override_with_MultiplyPercent_combines()
        {
            AttributeSet set = new AttributeSet();
            set.Define(Atk, new Attribute(100));

            Modifier ov = new Modifier(Atk, ModifierOp.Override, 50);
            Modifier mult = new Modifier(Atk, ModifierOp.MultiplyPercent, 100); // ×2
            set.Recompute(new[] { ov, mult });

            // 50 × 200/100 = 100
            Assert.AreEqual(100, set.GetCurrent(Atk));
        }

        [Test]
        public void Clamp_respects_MinMax()
        {
            AttributeSet set = new AttributeSet();
            set.Define(Hp, new Attribute(100, 0, 100));
            set.SetBase(Hp, 9999);
            Assert.AreEqual(100, set.GetBase(Hp), "MaxClamp 应限制 Base");
            set.SetBase(Hp, -10);
            Assert.AreEqual(0, set.GetBase(Hp), "MinClamp 应限制 Base");
        }

        [Test]
        public void GetCurrent_undefined_attribute_returns_zero()
        {
            AttributeSet set = new AttributeSet();
            Assert.AreEqual(0, set.GetCurrent(Hp));
            Assert.IsFalse(set.Has(Hp));
        }

        [Test]
        public void Recompute_MultiplyPercent_applies_each_modifier_independently()
        {
            // 两条 +20% 应当链式乘：100 × 1.2 × 1.2 = 144
            // （而不是先求和 +40% 然后一次乘 100 × 1.4 = 140）
            AttributeSet set = new AttributeSet();
            set.Define(Atk, new Attribute(100));

            Modifier m1 = new Modifier(Atk, ModifierOp.MultiplyPercent, 20);
            Modifier m2 = new Modifier(Atk, ModifierOp.MultiplyPercent, 20);
            set.Recompute(new[] { m1, m2 });

            Assert.AreEqual(144, set.GetCurrent(Atk));
        }

        [Test]
        public void Recompute_MultiplyPercent_multiple_chains_match_GAS_convention()
        {
            // 四条 +5% 应当 ×1.05^4 ≈ ×1.21550625
            // 整数链式乘（每步独立整除）：
            // 100 → 105 → 110 → 115 → 120
            // 注意：每次 (current * 105 / 100) 整除截断；100→105、105*105/100=110、
            // 110*105/100=115、115*105/100=120。
            // 这与原"先求和后乘 (100*1.20=120)"恰好相等是巧合，
            // 用 +7% 这种除不尽的场景来明确区分。
            AttributeSet set = new AttributeSet();
            set.Define(Atk, new Attribute(100));

            Modifier[] mods = new[]
            {
                new Modifier(Atk, ModifierOp.MultiplyPercent, 7),
                new Modifier(Atk, ModifierOp.MultiplyPercent, 7),
                new Modifier(Atk, ModifierOp.MultiplyPercent, 7),
            };
            set.Recompute(mods);

            // 链式：100 → 107 → 114 (107*107/100=114) → 121 (114*107/100=121)
            // 一次性求和：100 × (100+21)/100 = 121
            // 这里恰好相等不能区分；用 base=200 区分：
            //   链式：200 → 214 → 228 (214*107/100=228) → 243 (228*107/100=243)
            //   一次性：200 × 121/100 = 242（差 1）
            Assert.AreEqual(121, set.GetCurrent(Atk));

            set.Define(Atk, new Attribute(200));
            set.Recompute(mods);
            Assert.AreEqual(243, set.GetCurrent(Atk),
                "链式 ×1.07³ 与一次性 ×1.21 在 base=200 时应差 1（链式取大）");
        }

        [Test]
        public void Recompute_MultiplyPercent_order_with_negative_percents_truncates_down()
        {
            // -10% 与 +10% 不可交换（整数截断）：
            //   100 × 0.9 = 90，× 1.1 = 99
            //   100 × 1.1 = 110，× 0.9 = 99
            // 这次它们恰好相同。用 -7% / +7% 区分：
            //   100 → 93 (100*93/100=93) → 99 (93*107/100=99) ；
            //   100 → 107 → 99 (107*93/100=99)
            // 还是相同。用 -33% / +50% 区分：
            //   100 → 67 → 100 (67*150/100=100)
            //   100 → 150 → 100 (150*67/100=100)
            // 等价。验证一个真不等价的：先 -50% 再 +99%：
            //   100 → 50 → 99 (50*199/100=99)
            //   100 → 199 → 99 (199*50/100=99)
            // 仍等价（这是巧合于整数下 ab/100/100 的对称性）。
            // 所以这里只锁定语义可达性 + 不允许负 base：
            AttributeSet set = new AttributeSet();
            set.Define(Atk, new Attribute(100));

            Modifier neg = new Modifier(Atk, ModifierOp.MultiplyPercent, -25);
            Modifier pos = new Modifier(Atk, ModifierOp.MultiplyPercent, 25);
            set.Recompute(new[] { neg, pos });

            // 100 → 75 → 93 (75*125/100=93)
            Assert.AreEqual(93, set.GetCurrent(Atk));
        }

        [Test]
        public void Recompute_supports_extended_combat_attributes()
        {
            // 验证 Accuracy/Evasion/CritRate/CritDamage/Defense 走 Recompute 与基础属性等价
            AttributeSet set = new AttributeSet();
            set.Define(CommonAttributeIds.Accuracy, new Attribute(100, 0, 200));
            set.Define(CommonAttributeIds.Evasion, new Attribute(0, 0, 100));
            set.Define(CommonAttributeIds.CritRate, new Attribute(0, 0, 100));
            set.Define(CommonAttributeIds.CritDamage, new Attribute(150, 100, 999));
            set.Define(CommonAttributeIds.Defense, new Attribute(0, 0, 9999));

            Modifier accBoost = new Modifier(CommonAttributeIds.Accuracy, ModifierOp.Add, 10);
            Modifier critBoost = new Modifier(CommonAttributeIds.CritRate, ModifierOp.Add, 25);
            Modifier critDmgUp = new Modifier(CommonAttributeIds.CritDamage, ModifierOp.MultiplyPercent, 20);
            Modifier defBase = new Modifier(CommonAttributeIds.Defense, ModifierOp.Override, 50);

            set.Recompute(new[] { accBoost, critBoost, critDmgUp, defBase });

            Assert.AreEqual(110, set.GetCurrent(CommonAttributeIds.Accuracy));
            Assert.AreEqual(0, set.GetCurrent(CommonAttributeIds.Evasion));
            Assert.AreEqual(25, set.GetCurrent(CommonAttributeIds.CritRate));
            Assert.AreEqual(180, set.GetCurrent(CommonAttributeIds.CritDamage)); // 150 × 120/100
            Assert.AreEqual(50, set.GetCurrent(CommonAttributeIds.Defense));
        }
    }
}
