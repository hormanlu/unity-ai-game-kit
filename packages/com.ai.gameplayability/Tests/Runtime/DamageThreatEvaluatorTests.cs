using System.Collections.Generic;
using NUnit.Framework;

namespace AI.GameplayAbility.Tests
{
    /// <summary>
    /// DamageEvaluator + ThreatEvaluator 业务契约测试。锁单调性、致命阈值、纯函数、
    /// 与 Aggregator 的集成（vector["total"] = damage + threat）。
    /// </summary>
    public class DamageThreatEvaluatorTests
    {
        private static AbilitySystem MakeUnit(int ownerId, int hp, int atk)
        {
            AbilitySystem unit = new AbilitySystem(ownerId);
            unit.AttributeSet.Define(CommonAttributeIds.Hp, new Attribute(hp, 0, 99999));
            unit.AttributeSet.Define(CommonAttributeIds.HpMax, new Attribute(hp, 0, 99999));
            unit.AttributeSet.Define(CommonAttributeIds.Atk, new Attribute(atk, 0, 99999));
            return unit;
        }

        // ---------------- DamageEvaluator ----------------

        [Test]
        public void Damage_base_equals_atk_times_weight()
        {
            DamageEvaluator dmg = new DamageEvaluator(atkWeight: 100, lethalBonus: 500);
            AbilitySystem caster = MakeUnit(1, hp: 100, atk: 25);
            AbilitySystem target = MakeUnit(2, hp: 100, atk: 10); // hp > atk → 不触发 lethal

            Dictionary<string, int> v = new Dictionary<string, int>();
            int total = dmg.Score(new EvaluationCandidate(caster, target, new AbilityId(1)), new EvaluationState(), v);

            Assert.AreEqual(2500, total);
            Assert.AreEqual(2500, v["damage"]);
            Assert.AreEqual(2500, v["damage:base"]);
            Assert.AreEqual(0, v["damage:lethal"]);
        }

        [Test]
        public void Damage_triggers_lethal_bonus_when_atk_can_kill_target()
        {
            DamageEvaluator dmg = new DamageEvaluator(atkWeight: 100, lethalBonus: 500);
            AbilitySystem caster = MakeUnit(1, hp: 100, atk: 30);
            AbilitySystem target = MakeUnit(2, hp: 30, atk: 5); // atk == hp → lethal

            Dictionary<string, int> v = new Dictionary<string, int>();
            int total = dmg.Score(new EvaluationCandidate(caster, target, new AbilityId(1)), new EvaluationState(), v);

            Assert.AreEqual(3000 + 500, total);
            Assert.AreEqual(500, v["damage:lethal"]);
        }

        [Test]
        public void Damage_score_is_monotonic_in_caster_atk()
        {
            DamageEvaluator dmg = new DamageEvaluator();
            AbilitySystem target = MakeUnit(2, hp: 50, atk: 10);

            int prev = int.MinValue;
            for (int atk = 1; atk <= 80; atk++)
            {
                AbilitySystem caster = MakeUnit(1, hp: 100, atk: atk);
                Dictionary<string, int> v = new Dictionary<string, int>();
                int s = dmg.Score(new EvaluationCandidate(caster, target, new AbilityId(1)), new EvaluationState(), v);
                Assert.GreaterOrEqual(s, prev, $"damage score must be non-decreasing in atk; atk={atk}");
                prev = s;
            }
        }

        [Test]
        public void Damage_handles_null_target_gracefully()
        {
            DamageEvaluator dmg = new DamageEvaluator();
            AbilitySystem caster = MakeUnit(1, hp: 100, atk: 20);

            Dictionary<string, int> v = new Dictionary<string, int>();
            int total = dmg.Score(new EvaluationCandidate(caster, null, new AbilityId(1)), new EvaluationState(), v);

            // target 为空：base 仍计算，lethal 因为 hp=0 不触发
            Assert.AreEqual(2000, total);
            Assert.AreEqual(0, v["damage:lethal"]);
        }

        [Test]
        public void Damage_is_pure_function_same_input_same_output()
        {
            DamageEvaluator dmg = new DamageEvaluator();
            AbilitySystem caster = MakeUnit(1, hp: 100, atk: 17);
            AbilitySystem target = MakeUnit(2, hp: 13, atk: 9);
            EvaluationCandidate cand = new EvaluationCandidate(caster, target, new AbilityId(1));

            Dictionary<string, int> v1 = new Dictionary<string, int>();
            Dictionary<string, int> v2 = new Dictionary<string, int>();
            int s1 = dmg.Score(cand, new EvaluationState { TurnIndex = 5 }, v1);
            int s2 = dmg.Score(cand, new EvaluationState { TurnIndex = 5 }, v2);

            Assert.AreEqual(s1, s2);
            Assert.AreEqual(v1["damage"], v2["damage"]);
            Assert.AreEqual(v1["damage:lethal"], v2["damage:lethal"]);
        }

        // ---------------- ThreatEvaluator ----------------

        [Test]
        public void Threat_base_equals_target_atk_times_weight_when_no_distance_context()
        {
            // 没塞 ThreatContext → distance=0 → proximity 满预算
            ThreatEvaluator threat = new ThreatEvaluator(atkWeight: 80, proximityBudget: 8, proximityWeight: 30);
            AbilitySystem caster = MakeUnit(1, hp: 100, atk: 10);
            AbilitySystem target = MakeUnit(2, hp: 100, atk: 25);

            Dictionary<string, int> v = new Dictionary<string, int>();
            int total = threat.Score(new EvaluationCandidate(caster, target, new AbilityId(1)), new EvaluationState(), v);

            Assert.AreEqual(25 * 80 + 8 * 30, total);
            Assert.AreEqual(25 * 80, v["threat:atk"]);
            Assert.AreEqual(8 * 30, v["threat:proximity"]);
        }

        [Test]
        public void Threat_proximity_decreases_with_distance_and_clamps_at_zero()
        {
            ThreatEvaluator threat = new ThreatEvaluator(atkWeight: 0, proximityBudget: 4, proximityWeight: 10);
            AbilitySystem caster = MakeUnit(1, hp: 100, atk: 0);
            AbilitySystem target = MakeUnit(2, hp: 100, atk: 0);

            int Score(int distance)
            {
                Dictionary<string, int> v = new Dictionary<string, int>();
                return threat.Score(
                    new EvaluationCandidate(caster, target, new AbilityId(1)),
                    new EvaluationState { Extra = new ThreatContext(distance) },
                    v);
            }

            Assert.AreEqual(40, Score(0));
            Assert.AreEqual(30, Score(1));
            Assert.AreEqual(0, Score(4));   // 等于预算 → 0
            Assert.AreEqual(0, Score(99));  // 远超预算 → clamp 0
        }

        [Test]
        public void Threat_score_is_monotonic_in_target_atk()
        {
            ThreatEvaluator threat = new ThreatEvaluator();
            AbilitySystem caster = MakeUnit(1, hp: 100, atk: 10);

            int prev = int.MinValue;
            for (int targetAtk = 0; targetAtk <= 50; targetAtk++)
            {
                AbilitySystem target = MakeUnit(2, hp: 100, atk: targetAtk);
                Dictionary<string, int> v = new Dictionary<string, int>();
                int s = threat.Score(
                    new EvaluationCandidate(caster, target, new AbilityId(1)),
                    new EvaluationState { Extra = new ThreatContext(2) },
                    v);
                Assert.GreaterOrEqual(s, prev, $"threat must be non-decreasing in target.atk; atk={targetAtk}");
                prev = s;
            }
        }

        [Test]
        public void Threat_score_is_monotonic_in_inverse_distance()
        {
            ThreatEvaluator threat = new ThreatEvaluator(atkWeight: 80, proximityBudget: 6, proximityWeight: 20);
            AbilitySystem caster = MakeUnit(1, hp: 100, atk: 10);
            AbilitySystem target = MakeUnit(2, hp: 100, atk: 15);

            int? prev = null;
            // distance 从大到小（越来越近）→ 分应当非递减
            for (int dist = 10; dist >= 0; dist--)
            {
                Dictionary<string, int> v = new Dictionary<string, int>();
                int s = threat.Score(
                    new EvaluationCandidate(caster, target, new AbilityId(1)),
                    new EvaluationState { Extra = new ThreatContext(dist) },
                    v);
                if (prev.HasValue)
                {
                    Assert.GreaterOrEqual(s, prev.Value, $"threat must be non-decreasing as distance decreases; dist={dist}");
                }
                prev = s;
            }
        }

        // ---------------- Aggregator integration ----------------

        [Test]
        public void Aggregator_sums_damage_and_threat_into_total()
        {
            DamageEvaluator dmg = new DamageEvaluator(atkWeight: 100, lethalBonus: 500);
            ThreatEvaluator threat = new ThreatEvaluator(atkWeight: 80, proximityBudget: 8, proximityWeight: 30);

            FactionEvaluatorAggregator agg = new FactionEvaluatorAggregator();
            agg.Register(dmg);
            agg.Register(threat);

            AbilitySystem caster = MakeUnit(1, hp: 100, atk: 20);
            AbilitySystem target = MakeUnit(2, hp: 50, atk: 15);

            Dictionary<string, int> v = new Dictionary<string, int>();
            int total = agg.Score(
                new EvaluationCandidate(caster, target, new AbilityId(1)),
                new EvaluationState { Extra = new ThreatContext(3) },
                v);

            int expectDamage = 20 * 100;            // hp=50 > atk=20 → no lethal
            int expectThreat = 15 * 80 + (8 - 3) * 30;
            Assert.AreEqual(expectDamage, v["damage"]);
            Assert.AreEqual(expectThreat, v["threat"]);
            Assert.AreEqual(expectDamage + expectThreat, total);
            Assert.AreEqual(total, v["total"]);
        }
    }
}
