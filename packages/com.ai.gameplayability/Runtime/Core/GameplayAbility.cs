using System;
using AI.GameplayTags;

namespace AI.GameplayAbility
{
    public enum AbilityKind
    {
        Active = 0,
        Passive = 1,
        Triggered = 2
    }

    /// <summary>
    /// 能力激活上下文。Battle Core 创建并传给 GameplayAbility.Activate。
    /// 解耦：GameplayAbility 不直接依赖 BattleSession，只通过 AbilityContext 操作 AbilitySystem 和环境。
    /// </summary>
    public sealed class AbilityContext
    {
        public AbilitySystem Caster { get; set; }
        public AbilitySystem Target { get; set; }
        public int TurnId { get; set; }
        public IGameplayCueSink CueSink { get; set; }
        public object Payload { get; set; } // 透传方向输入 / 棋盘 snapshot 等

        /// <summary>
        /// AI 决策输入槽位。允许为 null（玩家手动操作 / 单测路径）。
        /// 仅 AI 路径的 FactionAgent / 评估器 / LLM Hook 写入；Ability 体只读。
        /// </summary>
        public AIDecisionInputs AI { get; set; }
    }

    /// <summary>
    /// 能力基类。子类实现 CanActivate / Activate 具体逻辑。
    /// 简单 Ability 可走 GenericAbility 配表化，复杂 Ability（赵云冲刺）继承本类。
    /// </summary>
    public abstract class GameplayAbility
    {
        public AbilityId Id { get; }
        public AbilityKind Kind { get; }
        public AIGameplayTag[] AbilityTags { get; }
        public AIGameplayTagQuery ActivationRequired { get; }
        public AIGameplayTagQuery ActivationBlocked { get; }
        public int CostUltimateCharge { get; }
        public int CooldownTurns { get; }

        protected GameplayAbility(
            AbilityId id,
            AbilityKind kind,
            AIGameplayTag[] abilityTags = null,
            AIGameplayTagQuery activationRequired = null,
            AIGameplayTagQuery activationBlocked = null,
            int costUltimateCharge = 0,
            int cooldownTurns = 0)
        {
            if (!id.IsValid) throw new ArgumentException("AbilityId must be valid", nameof(id));
            Id = id;
            Kind = kind;
            AbilityTags = abilityTags ?? Array.Empty<AIGameplayTag>();
            ActivationRequired = activationRequired;
            ActivationBlocked = activationBlocked;
            CostUltimateCharge = Math.Max(0, costUltimateCharge);
            CooldownTurns = Math.Max(0, cooldownTurns);
        }

        public virtual bool CanActivate(AbilityContext ctx)
        {
            if (ctx == null || ctx.Caster == null) return false;
            if (ctx.Caster.IsOnCooldown(Id)) return false;
            if (CostUltimateCharge > 0)
            {
                int charge = ctx.Caster.AttributeSet.GetCurrent(CommonAttributeIds.UltimateCharge);
                if (charge < CostUltimateCharge) return false;
            }
            if (ActivationRequired != null && !ctx.Caster.Tags.MatchesQuery(ActivationRequired, null)) return false;
            if (ActivationBlocked != null && ctx.Caster.Tags.MatchesQuery(ActivationBlocked, null)) return false;
            return true;
        }

        public abstract void Activate(AbilityContext ctx);
    }

    /// <summary>
    /// 通用 Ability。Activate 时应用一组 GE 到目标。
    /// </summary>
    public sealed class GenericAbility : GameplayAbility
    {
        private readonly GameplayEffect[] m_effectsOnSelf;
        private readonly GameplayEffect[] m_effectsOnTarget;

        public GenericAbility(
            AbilityId id,
            AbilityKind kind,
            GameplayEffect[] effectsOnSelf = null,
            GameplayEffect[] effectsOnTarget = null,
            AIGameplayTag[] abilityTags = null,
            AIGameplayTagQuery activationRequired = null,
            AIGameplayTagQuery activationBlocked = null,
            int costUltimateCharge = 0,
            int cooldownTurns = 0)
            : base(id, kind, abilityTags, activationRequired, activationBlocked, costUltimateCharge, cooldownTurns)
        {
            m_effectsOnSelf = effectsOnSelf ?? Array.Empty<GameplayEffect>();
            m_effectsOnTarget = effectsOnTarget ?? Array.Empty<GameplayEffect>();
        }

        public override void Activate(AbilityContext ctx)
        {
            if (ctx == null || ctx.Caster == null) return;

            for (int i = 0; i < m_effectsOnSelf.Length; i++)
            {
                ctx.Caster.ApplyGameplayEffect(m_effectsOnSelf[i], ctx.Caster);
            }

            if (ctx.Target != null)
            {
                for (int i = 0; i < m_effectsOnTarget.Length; i++)
                {
                    ctx.Target.ApplyGameplayEffect(m_effectsOnTarget[i], ctx.Caster);
                }
            }
        }
    }
}
