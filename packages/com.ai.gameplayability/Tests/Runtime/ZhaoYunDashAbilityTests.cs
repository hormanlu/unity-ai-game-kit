using System.Collections.Generic;
using NUnit.Framework;
using AI.GameplayAbility.Examples;
using AI.GameplayTags;

namespace AI.GameplayAbility.Tests
{
    /// <summary>
    /// Sample 冲刺并行验证 Demo 测试。
    /// 等价于"同 seed 同输入产出同结果"：所有数值整数，
    /// 从不同次跑测都能得到完全一致的伤害序列。
    /// </summary>
    public class SampleDashAbilityTests
    {
        private static AbilitySystem MakeHero()
        {
            UnitIdentity id = new UnitIdentity(
                ownerId: 1,
                contentId: "hero_zhaoyun",
                faction: UnitFaction.Player,
                archetype: UnitArchetype.Hero,
                initiative: 180);

            AbilitySystem hero = new AbilitySystem(id);
            hero.AttributeSet.Define(CommonAttributeIds.Hp, new Attribute(800, 0, 9999));
            hero.AttributeSet.Define(CommonAttributeIds.HpMax, new Attribute(800, 1, 9999));
            hero.AttributeSet.Define(CommonAttributeIds.Atk, new Attribute(200));
            hero.AttributeSet.Define(CommonAttributeIds.UltimateCharge, new Attribute(100, 0, 100));
            hero.AttributeSet.Define(CommonAttributeIds.PierceCount, new Attribute(7)); // 多段穿透
            hero.AttributeSet.Define(CommonAttributeIds.PierceFalloff, new Attribute(20)); // 每次衰减 20%
            hero.GrantAbility(SampleDashAbility.CreateAbility());
            return hero;
        }

        private static AbilitySystem MakeMinion(int id, int hp, bool shield = false, int initiative = 50)
        {
            UnitIdentity ident = new UnitIdentity(
                ownerId: id,
                contentId: shield ? "enemy_shield" : "enemy_minion",
                faction: UnitFaction.Enemy,
                archetype: UnitArchetype.Minion,
                initiative: initiative,
                staticTags: shield ? new[] { SampleDashAbility.TagShield } : null);

            AbilitySystem unit = new AbilitySystem(ident);
            unit.AttributeSet.Define(CommonAttributeIds.Hp, new Attribute(hp, 0, 9999));
            unit.AttributeSet.Define(CommonAttributeIds.HpMax, new Attribute(hp, 1, 9999));
            unit.AttributeSet.Define(CommonAttributeIds.Atk, new Attribute(20));
            return unit;
        }

        [Test]
        public void Dash_through_seven_minions_consumes_all_pierce_and_triggers_LinkTimeL2()
        {
            AbilitySystem hero = MakeHero();
            List<AbilitySystem> targets = new List<AbilitySystem>();
            for (int i = 0; i < 7; i++)
            {
                targets.Add(MakeMinion(100 + i, hp: 80));
            }

            RecordingCueSink sink = new RecordingCueSink();
            SampleDashAbility.DashPayload payload = new SampleDashAbility.DashPayload(targets);
            AbilityContext ctx = new AbilityContext { CueSink = sink, Payload = payload };

            bool ok = hero.TryActivateAbility(SampleDashAbility.DashAbilityId, ctx);
            Assert.IsTrue(ok);

            Assert.AreEqual(7, payload.Resolution.HitOrder.Count);
            // 衰减序列：200, 160, 128, 102, 81, 64, 51（×0.8 取整逐次）
            Assert.AreEqual(new[] { 200, 160, 128, 102, 81, 64, 51 }, payload.Resolution.DamageDealt.ToArray());
            Assert.IsTrue(payload.Resolution.LinkTimeL2Triggered, "≥5 连斩应触发 L2 林克时间");

            // Cue 序列：DashStart + 7×DashHit + LinkTimeL2 + DashFinish
            int hits = 0;
            bool hasLink = false;
            for (int i = 0; i < sink.Entries.Count; i++)
            {
                if (sink.Entries[i].CueId == SampleDashAbility.CueDashHit) hits++;
                if (sink.Entries[i].CueId == SampleDashAbility.CueLinkTimeL2) hasLink = true;
            }
            Assert.AreEqual(7, hits);
            Assert.IsTrue(hasLink);
        }

        [Test]
        public void Shield_blocks_damage_but_consumes_pierce()
        {
            AbilitySystem hero = MakeHero();
            List<AbilitySystem> targets = new List<AbilitySystem>
            {
                MakeMinion(101, hp: 80, shield: true),
                MakeMinion(102, hp: 80, shield: false),
                MakeMinion(103, hp: 80, shield: false),
            };

            RecordingCueSink sink = new RecordingCueSink();
            SampleDashAbility.DashPayload payload = new SampleDashAbility.DashPayload(targets);
            AbilityContext ctx = new AbilityContext { CueSink = sink, Payload = payload };

            hero.TryActivateAbility(SampleDashAbility.DashAbilityId, ctx);

            Assert.AreEqual(3, payload.Resolution.HitOrder.Count);
            Assert.AreEqual(0, payload.Resolution.DamageDealt[0], "盾兵应不受伤害");
            // 盾兵也消耗势能：200 -> 160 (盾) -> 128 -> 102
            Assert.AreEqual(160, payload.Resolution.DamageDealt[1]);
            Assert.AreEqual(128, payload.Resolution.DamageDealt[2]);
        }

        [Test]
        public void Dash_is_deterministic_across_runs()
        {
            // 同输入两次跑测产出完全一致的 DamageDealt（重放友好）
            int[] FirstRunDamage()
            {
                AbilitySystem hero = MakeHero();
                List<AbilitySystem> targets = new List<AbilitySystem>();
                for (int i = 0; i < 5; i++) targets.Add(MakeMinion(200 + i, hp: 80));
                SampleDashAbility.DashPayload payload = new SampleDashAbility.DashPayload(targets);
                AbilityContext ctx = new AbilityContext { CueSink = NullCueSink.Instance, Payload = payload };
                hero.TryActivateAbility(SampleDashAbility.DashAbilityId, ctx);
                return payload.Resolution.DamageDealt.ToArray();
            }

            int[] a = FirstRunDamage();
            int[] b = FirstRunDamage();
            Assert.AreEqual(a, b);
        }
    }
}
