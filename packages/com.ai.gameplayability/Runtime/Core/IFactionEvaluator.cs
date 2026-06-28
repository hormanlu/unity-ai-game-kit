using System.Collections.Generic;

namespace AI.GameplayAbility
{
    /// <summary>
    /// L2 评估器接口。给定一个候选 (caster, target, ability)，输出一份**整数分数向量**。
    ///
    /// 设计原则：
    /// - **纯函数**：相同输入 → 相同输出。不读外部状态，不写日志。
    /// - **整数化**：所有维度分数为 int，避免浮点破坏重放。
    /// - **可组合**：FactionAgent 可以挂多个 IFactionEvaluator，按权重相加得到最终决策。
    /// - **可观测**：返回的 ScoreVector 直接落 AbilityContext.AI.ScoreVector，
    ///   驱动 AI WhyTrace 与 Replay debug。
    ///
    /// 当前阶段（v0）只锁接口与契约，不提供任何业务实现。
    /// 真业务评估器（DamageEvaluator / ThreatEvaluator / TempoEvaluator）后续再加。
    /// </summary>
    public interface IFactionEvaluator
    {
        /// <summary>评估器名字。用于落 ScoreVector key 和 WhyTrace。短词，建议 lower_snake_case。</summary>
        string Name { get; }

        /// <summary>
        /// 评估单个候选行动。返回单维分数（默认）或多维分数（写入 vector）。
        /// 实现应当：
        ///   1. 在 vector 里写入 self.Name -> totalScore；
        ///   2. 可选：写入 self.Name + ":" + dim -> 子分（用于调试拆分）；
        ///   3. 不修改 candidate / state。
        /// 返回值是该评估器对 candidate 的总分（也已写入 vector[Name]）。
        /// </summary>
        int Score(EvaluationCandidate candidate, EvaluationState state, IDictionary<string, int> vector);
    }

    /// <summary>
    /// 候选行动。caster 准备对 target 激活 abilityId。target 可为 null（自我 / 区域技能）。
    /// </summary>
    public readonly struct EvaluationCandidate
    {
        public readonly AbilitySystem Caster;
        public readonly AbilitySystem Target;
        public readonly AbilityId AbilityId;

        public EvaluationCandidate(AbilitySystem caster, AbilitySystem target, AbilityId abilityId)
        {
            Caster = caster;
            Target = target;
            AbilityId = abilityId;
        }
    }

    /// <summary>
    /// 评估时的全局只读快照。GAS 包不依赖 Battle Core，所以这里只放与 GAS 自身相关的轻量上下文。
    /// 棋盘格、阵营敌我等 Battle 侧上下文由 Battle 适配器在调用前塞入 Extra。
    /// </summary>
    public sealed class EvaluationState
    {
        /// <summary>当前回合编号（从 0 开始）。重放 debug 用。</summary>
        public int TurnIndex { get; set; }

        /// <summary>本次评估之前已经在本回合命中过的目标个数。L2 评估"连斩预算"时读。</summary>
        public int CurrentChainCount { get; set; }

        /// <summary>L2 评估自由透传字段。建议放 readonly snapshot，不要塞可变引用。</summary>
        public object Extra { get; set; }
    }

    /// <summary>
    /// 多评估器聚合器。按注册顺序执行，分数累加。
    /// 用法：
    ///   var agg = new FactionEvaluatorAggregator();
    ///   agg.Register(new DamageEvaluator());
    ///   agg.Register(new ThreatEvaluator());
    ///   int total = agg.Score(candidate, state, vector);
    ///
    /// 总分写入 vector["total"]。每个子评估器自己的分写入 vector[evaluator.Name]。
    /// </summary>
    public sealed class FactionEvaluatorAggregator
    {
        private readonly List<IFactionEvaluator> m_evaluators = new List<IFactionEvaluator>();

        public IReadOnlyList<IFactionEvaluator> Evaluators => m_evaluators;

        public void Register(IFactionEvaluator evaluator)
        {
            if (evaluator == null) return;
            m_evaluators.Add(evaluator);
        }

        public int Score(EvaluationCandidate candidate, EvaluationState state, IDictionary<string, int> vector)
        {
            if (vector == null) vector = new Dictionary<string, int>();
            int total = 0;
            for (int i = 0; i < m_evaluators.Count; i++)
            {
                total += m_evaluators[i].Score(candidate, state, vector);
            }
            vector["total"] = total;
            return total;
        }
    }
}
