using System;
using AI.GameplayTags;

namespace AI.GameplayAbility
{
    /// <summary>
    /// 敌方武将能力基类。约束敌方 Boss / 高阶武将的独立设计路径，与 GameplayAbility 保持同一接口。
    ///
    /// 设计依据：
    /// - <see cref="AI.GameplayAbility"/> 是通用基类，玩家武将与敌方武将都能继承。
    /// - 但根据 [AbilitySystem.md §10] 敌方武将与玩家武将"配表层各自独立、能力库共享"，
    ///   敌方武将通常具备不同的节奏：威慑值（Menace）、召唤、阶段切换、长 CD 必杀。
    /// - 这个抽象提供敌方专属的 hook：
    ///     - <see cref="ShouldEnterPhase"/>：基于 Hp 比 / 回合数切阶段
    ///     - <see cref="OnPhaseEntered"/>：阶段进入时给自身挂 GE（强化攻击 / 召唤兵）
    ///     - <see cref="GetMenaceCost"/>：每次激活消耗的威慑值（替代玩家的 UltimateCharge）
    ///
    /// 不强制：子类可以只 override Activate，其余 hook 留默认空实现。
    /// 这是**骨架**，不是业务实现。具体某个 Boss（如Sample Boss）的能力
    /// 在各自 Demo 类里继承本类填充。
    /// </summary>
    public abstract class EnemyHeroAbility : GameplayAbility
    {
        /// <summary>
        /// 当前阶段（0=初始，1/2/3=进阶）。子类按 Hp/回合切换。
        /// </summary>
        public int CurrentPhase { get; protected set; }

        protected EnemyHeroAbility(
            AbilityId id,
            AbilityKind kind,
            AIGameplayTag[] abilityTags = null,
            AIGameplayTagQuery activationRequired = null,
            AIGameplayTagQuery activationBlocked = null,
            int costUltimateCharge = 0,
            int cooldownTurns = 0)
            : base(id, kind, abilityTags, activationRequired, activationBlocked, costUltimateCharge, cooldownTurns)
        {
            CurrentPhase = 0;
        }

        /// <summary>
        /// 威慑值消耗。替代玩家路径的 UltimateCharge。返回 0 表示无消耗（普攻级别）。
        /// 默认实现：复用 base.CostUltimateCharge。
        /// </summary>
        public virtual int GetMenaceCost(AbilityContext ctx) => CostUltimateCharge;

        /// <summary>
        /// 在 Activate 之前由 Battle 侧调用，问"是否要进入下一阶段"。
        /// 子类典型实现：当 Hp ≤ 阈值或当前回合 ≥ 阈值时返回 true。
        /// 默认 false，保持单阶段。
        /// </summary>
        public virtual bool ShouldEnterPhase(AbilityContext ctx, int candidatePhase) => false;

        /// <summary>
        /// 进入阶段后的 hook。子类可以挂 GE / 触发 Cue / 召唤兵。默认空实现。
        /// </summary>
        public virtual void OnPhaseEntered(AbilityContext ctx, int newPhase)
        {
        }

        /// <summary>
        /// 在子类 Activate 起始处调一下，统一阶段切换流程：
        ///   if (ShouldEnterPhase(ctx, CurrentPhase + 1)) { CurrentPhase++; OnPhaseEntered(...) }
        /// </summary>
        protected void EvaluatePhaseTransition(AbilityContext ctx)
        {
            if (ctx == null) return;
            int next = CurrentPhase + 1;
            if (ShouldEnterPhase(ctx, next))
            {
                CurrentPhase = next;
                OnPhaseEntered(ctx, next);
            }
        }
    }
}
