using System.Collections.Generic;

namespace AI.Affix
{
    /// <summary>
    /// 词缀的单一贡献源（hero_base / enemy_base / quality / equipment / item / skill / talent ...）。
    ///
    /// 设计意图：
    /// - 领域系统保留自己的真源，只在需要表达构筑变化时贡献 affix_id。
    /// - 接口故意做得极小：只回 affix_id 列表，不直接造 AffixDef，也不绑定 GAS / Battle / Loot 的输出类型。
    /// </summary>
    public interface IAffixSource
    {
        /// <summary>
        /// 给定上下文，返回该源贡献的 affix_id 列表。返回 null / 空表示该源没有贡献。
        /// </summary>
        IReadOnlyList<string> CollectAffixIds(AffixSourceContext context);
    }
}
