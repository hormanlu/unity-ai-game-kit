using System;

namespace AI.Affix
{
    /// <summary>
    /// 词缀跨系统编译入口。Affix 包只定义协议，不知道 GAS、BattleRule、Ability 或 Loot 的具体类型。
    /// </summary>
    public interface IAffixCompiler<TOutput>
    {
        TOutput Compile(AffixDef def, AffixCompileContext context);
    }

    /// <summary>
    /// 编译上下文由调用方提供，保证输出可以追踪到来源，而不是只剩一条匿名数值修改。
    /// </summary>
    public readonly struct AffixCompileContext
    {
        public AffixCompileContext(string ownerId, string sourceSystem, string sourceId, int slot)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) throw new ArgumentException("Owner id is required.", nameof(ownerId));
            if (string.IsNullOrWhiteSpace(sourceSystem)) throw new ArgumentException("Source system is required.", nameof(sourceSystem));
            OwnerId = ownerId;
            SourceSystem = sourceSystem;
            SourceId = sourceId ?? string.Empty;
            Slot = slot;
        }

        public string OwnerId { get; }
        public string SourceSystem { get; }
        public string SourceId { get; }
        public int Slot { get; }
    }
}
