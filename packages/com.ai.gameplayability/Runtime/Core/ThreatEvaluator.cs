using System.Collections.Generic;

namespace AI.GameplayAbility
{
    /// <summary>
    /// L2 评估器：威胁维度。纯函数。
    ///
    /// 公式（v1，整数化）：
    ///   threat = target.Atk * AtkWeight + max(0, ProximityBudget - distance) * ProximityWeight
    ///
    /// 设计要点：
    /// - GAS 包 noEngineReferences=true，**距离不能直接读棋盘**。
    ///   棋盘距离由 Battle 适配器在调用前打包成 <see cref="ThreatContext"/> 塞入 EvaluationState.Extra。
    ///   未塞入时距离视为 0（最近，最大威胁），仍是纯函数行为。
    /// - **单调性**：target.Atk 越大 → 分越大；距离越近 → 分越大（也单增）。
    /// - **可解释**：写 vector["threat"]、vector["threat:atk"]、vector["threat:proximity"]。
    /// </summary>
    public sealed class ThreatEvaluator : IFactionEvaluator
    {
        public const string DefaultName = "threat";

        public ThreatEvaluator(
            int atkWeight = 80,
            int proximityBudget = 8,
            int proximityWeight = 30,
            string name = DefaultName)
        {
            AtkWeight = atkWeight;
            ProximityBudget = proximityBudget;
            ProximityWeight = proximityWeight;
            Name = string.IsNullOrEmpty(name) ? DefaultName : name;
        }

        public string Name { get; }

        /// <summary>target.Atk 的权重系数。默认 80。</summary>
        public int AtkWeight { get; }

        /// <summary>近邻预算。distance &lt;= ProximityBudget 时按差值线性加分。默认 8。</summary>
        public int ProximityBudget { get; }

        /// <summary>近邻线性权重。每靠近一格加 ProximityWeight 分。默认 30。</summary>
        public int ProximityWeight { get; }

        public int Score(EvaluationCandidate candidate, EvaluationState state, IDictionary<string, int> vector)
        {
            int targetAtk = candidate.Target != null
                ? candidate.Target.AttributeSet.GetCurrent(CommonAttributeIds.Atk)
                : 0;

            int distance = 0;
            if (state != null && state.Extra is ThreatContext ctx)
            {
                distance = ctx.DistanceToHero;
            }
            if (distance < 0) distance = 0;

            int atkScore = targetAtk * AtkWeight;
            int proximity = ProximityBudget - distance;
            if (proximity < 0) proximity = 0;
            int proximityScore = proximity * ProximityWeight;

            int total = atkScore + proximityScore;
            if (vector != null)
            {
                vector[Name] = total;
                vector[Name + ":atk"] = atkScore;
                vector[Name + ":proximity"] = proximityScore;
            }
            return total;
        }
    }

    /// <summary>
    /// ThreatEvaluator 的距离上下文。Battle 适配器构造后塞进 EvaluationState.Extra。
    /// 不可变，纯数据。距离单位为格（曼哈顿/切比雪夫由调用方决定，评估器不关心）。
    /// </summary>
    public readonly struct ThreatContext
    {
        public readonly int DistanceToHero;

        public ThreatContext(int distanceToHero)
        {
            DistanceToHero = distanceToHero;
        }
    }
}
