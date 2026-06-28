using System;
using System.Collections.Generic;
using AI.GameplayTags;

namespace AI.Affix
{
    /// <summary>
    /// 词缀层属性 ID。只表达"我要修改哪个属性槽"，不依赖 GAS 的 AttributeId。
    /// 具体系统在编译桥里映射到自己的运行时属性类型。
    /// </summary>
    public readonly struct AffixAttributeId : IEquatable<AffixAttributeId>
    {
        public static readonly AffixAttributeId Invalid = new AffixAttributeId(0);

        public AffixAttributeId(int id) { Id = id; }
        public int Id { get; }
        public bool IsValid => Id > 0;
        public bool Equals(AffixAttributeId other) => Id == other.Id;
        public override bool Equals(object obj) => obj is AffixAttributeId other && Equals(other);
        public override int GetHashCode() => Id;
        public override string ToString() => IsValid ? Id.ToString() : "Invalid";
        public static bool operator ==(AffixAttributeId a, AffixAttributeId b) => a.Equals(b);
        public static bool operator !=(AffixAttributeId a, AffixAttributeId b) => !a.Equals(b);
    }

    public enum AffixModifierOp
    {
        Add = 0,
        MultiplyPercent = 1,
        Override = 2
    }

    /// <summary>
    /// AffixDef 类型。Modifier / Trigger / AbilityReplace 都是词缀层声明，具体执行由外部编译桥决定。
    /// 详见 Docs/Technical/Framework/AffixSystem.md §3.1。
    /// </summary>
    public enum AffixKind
    {
        Modifier = 0,
        Trigger = 1,
        AbilityReplace = 2
    }

    /// <summary>
    /// AffixDef 作用域。与 proto AffixDefScope 对齐；用于 AffixSampler 池抽样过滤。
    /// </summary>
    public enum AffixScope
    {
        Enemy = 0,
        Battle = 1,
        Skill = 2,
        Item = 3,
        Equipment = 4,
        Boss = 5,
        HeroBase = 6,
        Quality = 7
    }

    /// <summary>
    /// AffixDef 分类。与 proto AffixDefCategory 对齐；用于 AffixSampler 池抽样过滤。
    /// </summary>
    public enum AffixCategory
    {
        Offense = 0,
        Defense = 1,
        Mobility = 2,
        Utility = 3,
        Resource = 4,
        Generation = 5
    }

    /// <summary>
    /// AffixDef 状态。Normal / Greater / Exclusive 仅表达词缀品质语义，具体生效规则由外部系统决定。
    /// </summary>
    public enum AffixState
    {
        Normal = 0,
        Greater = 1,
        Exclusive = 2
    }

    /// <summary>
    /// AffixEffect 单条作用类型。AttributeModify / AbilityTrigger / AbilityReplaceOp 由不同编译桥分别消费。
    /// </summary>
    public enum AffixEffectType
    {
        AttributeModify = 0,
        AbilityTrigger = 1,
        AbilityReplaceOp = 2
    }

    /// <summary>
    /// 单条词缀效果：一个属性修改 + 可选的 Tag 守卫。
    /// 整数化、不允许 Override（由转换器拒绝），Tag 守卫为运行时 AIGameplayTag 数组。
    /// </summary>
    [Serializable]
    public sealed class AffixEffect
    {
        public AffixEffectType EffectType;
        public AffixAttributeId AttributeId;
        public AffixModifierOp Op;
        public int Magnitude;

        /// <summary>目标必须匹配的 Tag。是否消费由具体编译桥决定。</summary>
        public AIGameplayTag[] TargetRequiredTags;

        /// <summary>来源必须匹配的 Tag。是否消费由具体编译桥决定。</summary>
        public AIGameplayTag[] SourceRequiredTags;

        public AffixEffect()
        {
            TargetRequiredTags = Array.Empty<AIGameplayTag>();
            SourceRequiredTags = Array.Empty<AIGameplayTag>();
        }
    }

    /// <summary>
    /// AffixDef POCO。proto 反序列化目标 / EditMode 单测构造目标。
    ///
    /// 字段裁剪（v0）：
    /// - 实装：AffixId / Kind=Modifier / Effects[].EffectType=AttributeModify / Magnitude / SourceRequiredTags
    /// - 占位：State / ManualFamily / AffixRank / Weight / TagsRequired / TagsBlocked / TargetRequiredTags（转换器不消费）
    ///
    /// R2 增量（不影响转换器，仅供 AffixPoolSampler / AffixDropPolicy / AffixBuffMutator 消费）：
    /// - <see cref="AffixGroupId"/>：主词缀分组键，同组同时只能命中一条（用于"主词缀互斥"）。
    /// - <see cref="MutexGroupIds"/>：附加互斥键集合，命中其中任一已抽中条目则跳过。
    /// - <see cref="MinLevel"/>/<see cref="MaxLevel"/>：等级生效区间（&lt;=0 视为不约束）。
    /// - <see cref="QualityWhitelist"/>：可被某 Quality 抽到的白名单（null/空 = 不约束）。
    /// - <see cref="IsPositive"/>：true=Buff（默认）；false=Debuff。AffixBuffMutator 反向词缀互转使用。
    /// - <see cref="ReverseAffixId"/>：与本词缀语义反向的另一条 affix_id（buff↔debuff 配对，可选）。
    ///
    /// 详见 Docs/Technical/Framework/AffixSystem.md §3。
    /// </summary>
    [Serializable]
    public sealed class AffixDef
    {
        public string AffixId;
        public string Name;
        public AffixScope Scope;
        public AffixCategory Category;
        public AffixKind Kind;
        public AffixState State;
        public int AffixRank;
        public int RankCap;
        public string ManualFamily;
        public int Weight;
        public AIGameplayTag[] TagsRequired;
        public AIGameplayTag[] TagsBlocked;
        public List<AffixEffect> Effects;

        // R2 增量字段
        public string AffixGroupId;
        public string[] MutexGroupIds;
        public int MinLevel;
        public int MaxLevel;
        public AffixQuality[] QualityWhitelist;
        public bool IsPositive;
        public string ReverseAffixId;

        public AffixDef()
        {
            AffixRank = 1;
            RankCap = 1;
            Scope = AffixScope.Battle;
            Category = AffixCategory.Offense;
            Kind = AffixKind.Modifier;
            State = AffixState.Normal;
            TagsRequired = Array.Empty<AIGameplayTag>();
            TagsBlocked = Array.Empty<AIGameplayTag>();
            Effects = new List<AffixEffect>();
            MutexGroupIds = Array.Empty<string>();
            QualityWhitelist = Array.Empty<AffixQuality>();
            IsPositive = true;
        }
    }

    /// <summary>
    /// 词缀掉落品质枚举（绿/蓝/紫/橙）。Common 仅用作占位。
    /// 与 ItemSlotQuality 不耦合，因为词缀品质生命周期长于 UI 颜色。
    /// </summary>
    public enum AffixQuality
    {
        Common = 0,
        Green = 1,
        Blue = 2,
        Purple = 3,
        Orange = 4
    }
}
