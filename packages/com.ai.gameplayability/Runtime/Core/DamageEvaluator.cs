using System.Collections.Generic;

namespace AI.GameplayAbility
{
    /// <summary>
    /// L2 评估器：伤害维度。纯函数。
    ///
    /// 公式（v1，整数化）：
    ///   base   = caster.Atk * AtkWeight
    ///   lethal = target.Hp &gt; 0 &amp;&amp; caster.Atk &gt;= target.Hp ? LethalBonus : 0
    ///   total  = base + lethal
    ///
    /// 设计要点：
    /// - **单调性**：caster.Atk 越大 → 总分越大（lethal 跨阈值跳跃也是单增的）。
    /// - **可解释**：写 vector["damage"]、vector["damage:base"]、vector["damage:lethal"]，
    ///   方便 WhyTrace 拆解。
    /// - **不读外部状态**：target 为空、属性未定义时返回 0，决不抛异常。
    /// - **整数化**：全部 int，禁止浮点（重放安全）。
    /// </summary>
    public sealed class DamageEvaluator : IFactionEvaluator
    {
        public const string DefaultName = "damage";

        public DamageEvaluator(int atkWeight = 100, int lethalBonus = 500, string name = DefaultName)
        {
            AtkWeight = atkWeight;
            LethalBonus = lethalBonus;
            Name = string.IsNullOrEmpty(name) ? DefaultName : name;
        }

        public string Name { get; }

        /// <summary>caster.Atk 的权重系数。默认 100，等价于"1 点攻击力 = 100 分"。</summary>
        public int AtkWeight { get; }

        /// <summary>致命一击额外加分。caster.Atk &gt;= target.Hp 时触发。默认 500。</summary>
        public int LethalBonus { get; }

        public int Score(EvaluationCandidate candidate, EvaluationState state, IDictionary<string, int> vector)
        {
            int atk = candidate.Caster != null
                ? candidate.Caster.AttributeSet.GetCurrent(CommonAttributeIds.Atk)
                : 0;

            int targetHp = candidate.Target != null
                ? candidate.Target.AttributeSet.GetCurrent(CommonAttributeIds.Hp)
                : 0;

            int baseScore = atk * AtkWeight;
            int lethal = (targetHp > 0 && atk >= targetHp) ? LethalBonus : 0;
            int total = baseScore + lethal;

            if (vector != null)
            {
                vector[Name] = total;
                vector[Name + ":base"] = baseScore;
                vector[Name + ":lethal"] = lethal;
            }
            return total;
        }
    }
}
