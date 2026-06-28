using System;
using System.Collections.Generic;
using AI.GameplayTags;

namespace AI.GameplayAbility
{
    public enum EffectDurationKind
    {
        Instant = 0,
        Duration = 1,
        Infinite = 2
    }

    /// <summary>
    /// 叠加策略：当同一 GE 被多次 Apply 时如何处理。
    /// - None: 每次 Apply 都新增一条 ActiveEffect 实例（v0.2 默认行为）
    /// - AggregateByEffectId: 按 EffectId 聚合，单实例 + StackCount，刷新 RemainingTurns
    /// - AggregateBySource: 按 (EffectId, SourceUnitId) 聚合
    /// </summary>
    public enum StackingPolicy
    {
        None = 0,
        AggregateByEffectId = 1,
        AggregateBySource = 2
    }

    /// <summary>
    /// GameplayEffect 定义。一份 GE 定义可被多次实例化（每次 ApplyGameplayEffect 产生一个 ActiveEffect）。
    /// </summary>
    public sealed class GameplayEffect
    {
        public EffectId Id { get; }
        public EffectDurationKind DurationKind { get; }
        public int DurationTurns { get; }
        public IReadOnlyList<Modifier> Modifiers { get; }
        public AIGameplayTag[] GrantedTags { get; }
        public AIGameplayTag[] RemovedTags { get; }
        public AIGameplayTagQuery TargetRequired { get; }
        public IReadOnlyList<CueId> Cues { get; }

        // Stacking
        public StackingPolicy Stacking { get; }
        public int MaxStacks { get; }

        // Periodic
        public int PeriodTurns { get; }
        public IReadOnlyList<Modifier> PeriodicModifiers { get; }

        public GameplayEffect(
            EffectId id,
            EffectDurationKind durationKind,
            int durationTurns,
            IEnumerable<Modifier> modifiers = null,
            AIGameplayTag[] grantedTags = null,
            AIGameplayTag[] removedTags = null,
            AIGameplayTagQuery targetRequired = null,
            IEnumerable<CueId> cues = null,
            StackingPolicy stacking = StackingPolicy.None,
            int maxStacks = 1,
            int periodTurns = 0,
            IEnumerable<Modifier> periodicModifiers = null)
        {
            if (!id.IsValid) throw new ArgumentException("EffectId must be valid", nameof(id));
            Id = id;
            DurationKind = durationKind;
            DurationTurns = durationKind == EffectDurationKind.Duration ? Math.Max(1, durationTurns) : 0;
            Modifiers = modifiers != null ? new List<Modifier>(modifiers) : (IReadOnlyList<Modifier>)Array.Empty<Modifier>();
            GrantedTags = grantedTags ?? Array.Empty<AIGameplayTag>();
            RemovedTags = removedTags ?? Array.Empty<AIGameplayTag>();
            TargetRequired = targetRequired;
            Cues = cues != null ? new List<CueId>(cues) : (IReadOnlyList<CueId>)Array.Empty<CueId>();
            Stacking = stacking;
            MaxStacks = Math.Max(1, maxStacks);
            PeriodTurns = Math.Max(0, periodTurns);
            PeriodicModifiers = periodicModifiers != null
                ? new List<Modifier>(periodicModifiers)
                : (IReadOnlyList<Modifier>)Array.Empty<Modifier>();
        }
    }

    /// <summary>
    /// 已挂载在 AbilitySystem 上的 GE 实例。Instant GE 应用后立即结算并丢弃，不会出现在这里。
    /// </summary>
    public sealed class ActiveEffect
    {
        public GameplayEffect Effect { get; }
        public int RemainingTurns;
        public int? SourceUnitId;

        // Stacking
        public int StackCount;

        // Periodic
        public int TurnsUntilNextTick;

        public ActiveEffect(GameplayEffect effect, int? sourceUnitId)
        {
            Effect = effect ?? throw new ArgumentNullException(nameof(effect));
            SourceUnitId = sourceUnitId;
            RemainingTurns = effect.DurationKind == EffectDurationKind.Duration ? effect.DurationTurns : -1;
            StackCount = 1;
            TurnsUntilNextTick = effect.PeriodTurns > 0 ? effect.PeriodTurns : 0;
        }

        public bool IsExpired => Effect.DurationKind == EffectDurationKind.Duration && RemainingTurns <= 0;
        public bool IsInfinite => Effect.DurationKind == EffectDurationKind.Infinite;
        public bool IsPeriodic => Effect.PeriodTurns > 0 && Effect.PeriodicModifiers.Count > 0;
    }
}
