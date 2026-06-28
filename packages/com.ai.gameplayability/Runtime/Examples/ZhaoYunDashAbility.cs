using System;
using System.Collections.Generic;
using AI.GameplayTags;

namespace AI.GameplayAbility.Examples
{
    /// <summary>
    /// 通用冲刺能力 GAS 并行验证 Demo（多段穿透标杆）。
    ///
    /// 目的：
    /// - 不替换内核 HeroActionResolver；只在 GAS 域内独立跑一遍同样的逻辑，
    ///   验证 AbilitySystem / GameplayEffect / Tag / Cue 在「冲刺穿透 + 衰减 + 林克时间触发」
    ///   场景下行为一致、整数化无浮点误差、可重放。
    /// - 这个文件是配表填充器 + 序列驱动器，明日可作为「同 seed 同输入产出同结果」的对照样本。
    ///
    /// 关键约束：
    /// - 整数先手值（Sample Hero=180，盾兵=80，弓兵=60）
    /// - 攻击百分比衰减：每穿透 1 个目标，下一次伤害 ×(100-PierceFalloff)/100
    /// - 穿透次数（PierceCount）扣完即停
    /// - 累计连斩 ≥5 触发 L2 林克时间 Cue（CueId.LinkTimeL2）
    /// </summary>
    public static class SampleDashAbility
    {
        // ---- ID 常量（Demo 范围内自洽，正式配表落地时与项目能力表对齐） ----
        public static readonly AbilityId DashAbilityId = new AbilityId(1001);
        public static readonly EffectId PierceDamageEffectId = new EffectId(2001);
        public static readonly EffectId LinkTimeMarkEffectId = new EffectId(2002);

        public static readonly CueId CueDashStart = new CueId(5001);
        public static readonly CueId CueDashHit = new CueId(5002);
        public static readonly CueId CueDashFinish = new CueId(5003);
        public static readonly CueId CueLinkTimeL2 = new CueId(5004);

        public static readonly AIGameplayTag TagShield = new AIGameplayTag(2001);
        public static readonly AIGameplayTag TagDashing = new AIGameplayTag(2002);

        // 旧别名保留，向后兼容；权威值来自 LinkTimeThresholds.ChainThresholdL2。
        public const int LinkTimeL2_ChainThreshold = LinkTimeThresholds.ChainThresholdL2;

        /// <summary>
        /// 创建通用样例能力实例并 grant 到 caster。Demo 用，不读配表。
        /// </summary>
        public static GameplayAbility CreateAbility()
        {
            return new SampleDashImpl(
                DashAbilityId,
                AbilityKind.Active,
                costUltimateCharge: 80,
                cooldownTurns: 0);
        }

        /// <summary>
        /// 一次冲刺的结算结果（Demo 用，便于单测断言）。
        /// </summary>
        public sealed class DashResolution
        {
            public List<int> HitOrder { get; } = new List<int>();
            public List<int> DamageDealt { get; } = new List<int>();
            public int TotalKills;
            public bool LinkTimeL2Triggered;
        }

        private sealed class SampleDashImpl : GameplayAbility
        {
            public SampleDashImpl(AbilityId id, AbilityKind kind, int costUltimateCharge, int cooldownTurns)
                : base(id, kind, abilityTags: null, activationRequired: null, activationBlocked: null,
                       costUltimateCharge: costUltimateCharge, cooldownTurns: cooldownTurns)
            {
            }

            public override void Activate(AbilityContext ctx)
            {
                if (ctx?.Caster == null) return;
                if (!(ctx.Payload is DashPayload payload)) return;

                AbilitySystem caster = ctx.Caster;
                IGameplayCueSink cue = ctx.CueSink ?? NullCueSink.Instance;
                cue.OnCue(CueDashStart, caster, null);

                int pierceLeft = caster.AttributeSet.GetCurrent(CommonAttributeIds.PierceCount);
                int falloffPercent = caster.AttributeSet.GetCurrent(CommonAttributeIds.PierceFalloff);
                int atk = caster.AttributeSet.GetCurrent(CommonAttributeIds.Atk);

                if (pierceLeft <= 0) pierceLeft = payload.Targets.Count; // 默认无限穿透
                if (falloffPercent < 0) falloffPercent = 0;
                if (falloffPercent > 100) falloffPercent = 100;

                DashResolution result = payload.Resolution ?? new DashResolution();
                int dmgScaled = atk;

                for (int i = 0; i < payload.Targets.Count && pierceLeft > 0; i++)
                {
                    AbilitySystem target = payload.Targets[i];
                    if (target == null || !target.IsAlive) continue;

                    // 盾兵（TagShield）阻挡：消耗一次穿透但不造成伤害
                    if (target.Tags.HasTagExact(TagShield))
                    {
                        cue.OnCue(CueDashHit, caster, target);
                        result.HitOrder.Add(target.OwnerId);
                        result.DamageDealt.Add(0);
                        pierceLeft--;
                        // 衰减仍生效（盾兵也消耗冲刺势能）
                        dmgScaled = (int)((long)dmgScaled * (100 - falloffPercent) / 100);
                        continue;
                    }

                    GameplayEffect dmg = new GameplayEffect(
                        PierceDamageEffectId,
                        EffectDurationKind.Instant,
                        0,
                        new[] { new Modifier(CommonAttributeIds.Hp, ModifierOp.Add, -dmgScaled) });
                    target.ApplyGameplayEffect(dmg, caster);

                    cue.OnCue(CueDashHit, caster, target);
                    result.HitOrder.Add(target.OwnerId);
                    result.DamageDealt.Add(dmgScaled);

                    if (!target.IsAlive) result.TotalKills++;

                    pierceLeft--;
                    dmgScaled = (int)((long)dmgScaled * (100 - falloffPercent) / 100);
                }

                if (result.HitOrder.Count >= LinkTimeL2_ChainThreshold)
                {
                    cue.OnCue(CueLinkTimeL2, caster, null);
                    result.LinkTimeL2Triggered = true;
                }

                cue.OnCue(CueDashFinish, caster, null);
                payload.Resolution = result;
            }
        }

        public sealed class DashPayload
        {
            public IReadOnlyList<AbilitySystem> Targets { get; }
            public DashResolution Resolution;

            public DashPayload(IReadOnlyList<AbilitySystem> targets)
            {
                Targets = targets ?? throw new ArgumentNullException(nameof(targets));
            }
        }
    }
}
