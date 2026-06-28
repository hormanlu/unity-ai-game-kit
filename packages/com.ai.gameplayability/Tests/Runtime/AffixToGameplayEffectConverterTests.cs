using System.Collections.Generic;
using NUnit.Framework;
using AI.Affix;
using AI.GameplayAbility;
using AI.GameplayAbility.AffixBridge;
using AI.GameplayTags;

namespace AI.GameplayAbility.Tests
{
    /// <summary>
    /// AffixToGameplayEffectConverter v0 行为验证。
    /// 详见 Docs/Technical/Framework/AffixSystem.md §4。
    /// </summary>
    public class AffixToGameplayEffectConverterTests
    {
        private static AffixDef NewModifierAffix(string id, params AffixEffect[] effects)
        {
            AffixDef def = new AffixDef
            {
                AffixId = id,
                Name = id,
                Kind = AffixKind.Modifier,
                State = AffixState.Normal,
                Effects = new List<AffixEffect>(effects)
            };
            return def;
        }

        private static AffixEffect AttrEff(AffixAttributeId attr, AffixModifierOp op, int magnitude,
            AIGameplayTag[] sourceTags = null)
        {
            return new AffixEffect
            {
                EffectType = AffixEffectType.AttributeModify,
                AttributeId = attr,
                Op = op,
                Magnitude = magnitude,
                SourceRequiredTags = sourceTags
            };
        }

        [Test]
        public void TryConvert_ModifierKind_BuildsInfiniteGEWithModifiers()
        {
            AffixDef def = NewModifierAffix("affix.atk_plus_5",
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 5),
                AttrEff(new AffixAttributeId(CommonAttributeIds.HpMax.Id), AffixModifierOp.MultiplyPercent, 10));

            GameplayEffect ge = AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1, slot: 0);

            Assert.IsNotNull(ge);
            Assert.AreEqual(EffectDurationKind.Infinite, ge.DurationKind);
            Assert.AreEqual(2, ge.Modifiers.Count);
            Assert.AreEqual(CommonAttributeIds.Atk, ge.Modifiers[0].Target);
            Assert.AreEqual(ModifierOp.Add, ge.Modifiers[0].Op);
            Assert.AreEqual(5, ge.Modifiers[0].MagnitudeValue);
            Assert.AreEqual(CommonAttributeIds.HpMax, ge.Modifiers[1].Target);
            Assert.AreEqual(ModifierOp.MultiplyPercent, ge.Modifiers[1].Op);
            Assert.AreEqual(10, ge.Modifiers[1].MagnitudeValue);
            Assert.IsNull(ge.TargetRequired, "无 SourceRequiredTags 时不拼装 TargetRequired");
            Assert.AreEqual(0, ge.GrantedTags.Length, "v0 不输出 GrantedTags");
            Assert.AreEqual(0, ge.RemovedTags.Length, "v0 不输出 RemovedTags");
        }

        [Test]
        public void TryConvert_TriggerKind_ReturnsNull()
        {
            AffixDef def = NewModifierAffix("affix.trigger.x",
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 5));
            def.Kind = AffixKind.Trigger;

            Assert.IsNull(AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1));
        }

        [Test]
        public void TryConvert_AbilityReplaceKind_ReturnsNull()
        {
            AffixDef def = NewModifierAffix("affix.replace.x",
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 5));
            def.Kind = AffixKind.AbilityReplace;

            Assert.IsNull(AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1));
        }

        [Test]
        public void TryConvert_NullOrEmptyEffects_ReturnsNull()
        {
            Assert.IsNull(AffixToGameplayEffectConverter.TryConvert(null, ownerId: 1));

            AffixDef empty = NewModifierAffix("affix.empty");
            Assert.IsNull(AffixToGameplayEffectConverter.TryConvert(empty, ownerId: 1));
        }

        [Test]
        public void TryConvert_OverrideOpFiltered_AndOnlyOverrideReturnsNull()
        {
            AffixDef def = NewModifierAffix("affix.only_override",
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Override, 999));

            Assert.IsNull(AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1),
                "全部 Effect 都是 Override 时应返回 null");
        }

        [Test]
        public void TryConvert_OverrideOpFiltered_ButOthersKept()
        {
            AffixDef def = NewModifierAffix("affix.mixed",
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Override, 999),
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 7));

            GameplayEffect ge = AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1);
            Assert.IsNotNull(ge);
            Assert.AreEqual(1, ge.Modifiers.Count, "Override 被丢，Add 保留");
            Assert.AreEqual(ModifierOp.Add, ge.Modifiers[0].Op);
            Assert.AreEqual(7, ge.Modifiers[0].MagnitudeValue);
        }

        [Test]
        public void TryConvert_NonAttributeModifyEffect_Skipped()
        {
            AffixDef def = NewModifierAffix("affix.with_trigger_eff",
                new AffixEffect
                {
                    EffectType = AffixEffectType.AbilityTrigger,
                    AttributeId = new AffixAttributeId(CommonAttributeIds.Atk.Id),
                    Op = AffixModifierOp.Add,
                    Magnitude = 5
                });

            Assert.IsNull(AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1),
                "v0 仅消费 AttributeModify 类型的 Effect");
        }

        [Test]
        public void TryConvert_InvalidAttributeId_Skipped()
        {
            AffixDef def = NewModifierAffix("affix.bad_attr",
                AttrEff(AffixAttributeId.Invalid, AffixModifierOp.Add, 5));

            Assert.IsNull(AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1));
        }

        [Test]
        public void TryConvert_SourceRequiredTags_BuildsTargetRequiredQuery()
        {
            AIGameplayTag warriorStance = new AIGameplayTag(101);
            AIGameplayTag berserk = new AIGameplayTag(102);

            AffixDef def = NewModifierAffix("affix.cond_atk",
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 8,
                    sourceTags: new[] { warriorStance, berserk }));

            GameplayEffect ge = AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1);

            Assert.IsNotNull(ge);
            Assert.IsNotNull(ge.TargetRequired);
            Assert.AreEqual(2, ge.TargetRequired.All.Length);
            Assert.AreEqual(warriorStance.Id, ge.TargetRequired.All[0].Id);
            Assert.AreEqual(berserk.Id, ge.TargetRequired.All[1].Id);
            Assert.AreEqual(0, ge.TargetRequired.Any.Length);
            Assert.AreEqual(0, ge.TargetRequired.None.Length);
        }

        [Test]
        public void Apply_AddOnAtk_AccumulatesIntoCurrent()
        {
            AbilitySystem unit = new AbilitySystem(1);
            unit.AttributeSet.Define(CommonAttributeIds.Atk, new Attribute(30));

            AffixDef def = NewModifierAffix("affix.atk_plus_5",
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 5));

            GameplayEffect ge = AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1);
            Assert.IsNotNull(ge);

            unit.ApplyGameplayEffect(ge, null);
            Assert.AreEqual(35, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk));
            Assert.AreEqual(30, unit.AttributeSet.GetBase(CommonAttributeIds.Atk),
                "Infinite GE 仅作用于 Current，不写 Base");
        }

        [Test]
        public void Apply_MultiplyPercent_AfterAdd_OnAtk()
        {
            AbilitySystem unit = new AbilitySystem(1);
            unit.AttributeSet.Define(CommonAttributeIds.Atk, new Attribute(30));

            AffixDef def = NewModifierAffix("affix.atk_combo",
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 10),
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.MultiplyPercent, 50));

            GameplayEffect ge = AffixToGameplayEffectConverter.TryConvert(def, ownerId: 1);
            Assert.IsNotNull(ge);

            unit.ApplyGameplayEffect(ge, null);
            // Recompute: (30 + 10) * (100 + 50)/100 = 60
            Assert.AreEqual(60, unit.AttributeSet.GetCurrent(CommonAttributeIds.Atk));
        }

        [Test]
        public void DeriveEffectId_StableForSameInputs()
        {
            EffectId a = AffixToGameplayEffectConverter.DeriveEffectId(7, "affix.x", 2);
            EffectId b = AffixToGameplayEffectConverter.DeriveEffectId(7, "affix.x", 2);
            Assert.AreEqual(a, b);
            Assert.IsTrue(a.IsValid);
        }

        [Test]
        public void DeriveEffectId_DiffersByOwnerOrAffixOrSlot()
        {
            EffectId baseId = AffixToGameplayEffectConverter.DeriveEffectId(1, "affix.x", 0);
            Assert.AreNotEqual(baseId, AffixToGameplayEffectConverter.DeriveEffectId(2, "affix.x", 0));
            Assert.AreNotEqual(baseId, AffixToGameplayEffectConverter.DeriveEffectId(1, "affix.y", 0));
            Assert.AreNotEqual(baseId, AffixToGameplayEffectConverter.DeriveEffectId(1, "affix.x", 1));
        }

        [Test]
        public void DeriveEffectId_AlwaysPositive()
        {
            // 几个边缘输入：负 ownerId / 空 affixId / 大 slot
            Assert.IsTrue(AffixToGameplayEffectConverter.DeriveEffectId(-1, "affix.x", 0).IsValid);
            Assert.IsTrue(AffixToGameplayEffectConverter.DeriveEffectId(0, null, 0).IsValid);
            Assert.IsTrue(AffixToGameplayEffectConverter.DeriveEffectId(int.MaxValue, "z", int.MaxValue).IsValid);
        }

        // ---- AffixDefRegistry ----

        [Test]
        public void Registry_RegisterAndTryGet_Roundtrip()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            AffixDef def = NewModifierAffix("affix.atk_plus_5",
                AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 5));
            reg.Register(def);

            Assert.AreEqual(1, reg.Count);
            Assert.IsTrue(reg.Contains("affix.atk_plus_5"));
            Assert.IsTrue(reg.TryGet("affix.atk_plus_5", out AffixDef got));
            Assert.AreSame(def, got);
        }

        [Test]
        public void Registry_DuplicateIdThrows()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            reg.Register(NewModifierAffix("affix.dup", AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 1)));
            Assert.Throws<System.ArgumentException>(() =>
                reg.Register(NewModifierAffix("affix.dup", AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 2))));
        }

        [Test]
        public void Registry_EmptyAffixIdThrows()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            AffixDef def = NewModifierAffix("", AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 1));
            Assert.Throws<System.ArgumentException>(() => reg.Register(def));
        }

        [Test]
        public void Registry_TryGet_MissingReturnsFalse()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            Assert.IsFalse(reg.TryGet("affix.missing", out AffixDef _));
            Assert.IsFalse(reg.TryGet(null, out AffixDef _));
            Assert.IsFalse(reg.TryGet("", out AffixDef _));
        }

        [Test]
        public void Registry_RegisterAll_PartialFailLeavesPriorRegistrations()
        {
            AffixDefRegistry reg = new AffixDefRegistry();
            AffixDef ok = NewModifierAffix("affix.ok", AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 1));
            AffixDef bad = NewModifierAffix("", AttrEff(new AffixAttributeId(CommonAttributeIds.Atk.Id), AffixModifierOp.Add, 1));

            Assert.Throws<System.ArgumentException>(() => reg.RegisterAll(new[] { ok, bad }));
            // ok 已经写入，bad fail-fast；不做回滚（启动期数据问题应该直接挂掉）。
            Assert.IsTrue(reg.Contains("affix.ok"));
        }
    }
}
