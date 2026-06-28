using System.Collections.Generic;

namespace AI.GameplayAbility
{
    /// <summary>
    /// AI 决策输入槽位。预留给 FactionAgent / UnitController / L2 评估器 / L4 LLM Hook 注入上下文。
    ///
    /// 当前是"占位空袋子"：所有字段可选，调用 GameplayAbility 不依赖任何字段非空。
    /// 后续真接入时各层往里补：
    ///   - L2 评估器 → ScoreVector / WhyTrace
    ///   - FactionAgent → ThreatMap / KillablePriority
    ///   - L4 LLM → IntentTag / ChatTrace
    ///
    /// 不要在这里塞业务逻辑；Ability 只读取，AI 层只写入。
    /// </summary>
    public sealed class AIDecisionInputs
    {
        /// <summary>
        /// 决策来源：用于回放可观测性 + 调试。建议短词，如 "rule" / "score" / "llm"。
        /// </summary>
        public string Source { get; set; }

        /// <summary>
        /// L2 评估器算分向量。string 维度名 -> 整数分数（保持整数确定性）。
        /// </summary>
        public Dictionary<string, int> ScoreVector { get; set; }

        /// <summary>
        /// 决策可解释链路。每一步一行短文本，用于 replay debug，不影响行为。
        /// </summary>
        public List<string> WhyTrace { get; set; }

        /// <summary>
        /// LLM Hook 返回的意图标签（如果走过 L4），不强制 schema。
        /// </summary>
        public string IntentTag { get; set; }

        /// <summary>
        /// 任意上层透传（如 FactionAgent 的局部状态快照）。最后兜底，不要滥用。
        /// </summary>
        public object Extra { get; set; }
    }
}
