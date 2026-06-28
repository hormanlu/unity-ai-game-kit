using System;
using System.Collections.Generic;
using AI.GameplayTags;

namespace AI.GameplayAbility
{
    /// <summary>
    /// AbilitySystem 容器。挂在 Unit 上。每个战斗对象一个。
    /// 持有：AttributeSet + Tags + 已挂 Ability 列表 + 已应用的持续 GE 列表 + 冷却。
    ///
    /// 所有数值流由本容器收口。BattleSession / TurnResolver 只发指令、读 snapshot。
    /// </summary>
    public sealed class AbilitySystem
    {
        private readonly List<GameplayAbility> m_abilities = new List<GameplayAbility>();
        private readonly List<ActiveEffect> m_activeEffects = new List<ActiveEffect>();
        private readonly Dictionary<AbilityId, int> m_cooldowns = new Dictionary<AbilityId, int>();
        private readonly AIGameplayTagContainer m_tags = new AIGameplayTagContainer();
        private readonly AttributeSet m_attributeSet = new AttributeSet();

        public AbilitySystem(int ownerId)
        {
            OwnerId = ownerId;
        }

        public AbilitySystem(UnitIdentity identity) : this(identity?.OwnerId ?? 0)
        {
            Identity = identity;
            if (identity != null)
            {
                for (int i = 0; i < identity.StaticTags.Length; i++)
                {
                    m_tags.AddTag(identity.StaticTags[i]);
                }
            }
        }

        public int OwnerId { get; }

        /// <summary>可选的单元身份。Battle Core 桥接时填入；GAS 内部仅在需要朝向/阵营/先手值时读取。</summary>
        public UnitIdentity Identity { get; }

        public AttributeSet AttributeSet => m_attributeSet;
        public AIGameplayTagContainer Tags => m_tags;
        public IReadOnlyList<GameplayAbility> Abilities => m_abilities;
        public IReadOnlyList<ActiveEffect> ActiveEffects => m_activeEffects;

        // -------- Ability 挂载 --------

        public void GrantAbility(GameplayAbility ability)
        {
            if (ability == null) throw new ArgumentNullException(nameof(ability));
            for (int i = 0; i < m_abilities.Count; i++)
            {
                if (m_abilities[i].Id == ability.Id) return;
            }
            m_abilities.Add(ability);
        }

        public bool RemoveAbility(AbilityId id)
        {
            for (int i = 0; i < m_abilities.Count; i++)
            {
                if (m_abilities[i].Id == id)
                {
                    m_abilities.RemoveAt(i);
                    m_cooldowns.Remove(id);
                    return true;
                }
            }
            return false;
        }

        public GameplayAbility FindAbility(AbilityId id)
        {
            for (int i = 0; i < m_abilities.Count; i++)
            {
                if (m_abilities[i].Id == id) return m_abilities[i];
            }
            return null;
        }

        public bool IsOnCooldown(AbilityId id)
        {
            return m_cooldowns.TryGetValue(id, out int remaining) && remaining > 0;
        }

        public int GetCooldownRemaining(AbilityId id)
        {
            return m_cooldowns.TryGetValue(id, out int remaining) ? remaining : 0;
        }

        // -------- Activate --------

        public bool TryActivateAbility(AbilityId id, AbilityContext ctx)
        {
            GameplayAbility ability = FindAbility(id);
            if (ability == null) return false;
            if (ctx == null) ctx = new AbilityContext();
            ctx.Caster = this;
            if (!ability.CanActivate(ctx)) return false;

            // CommitCost
            if (ability.CostUltimateCharge > 0)
            {
                int cur = m_attributeSet.GetCurrent(CommonAttributeIds.UltimateCharge);
                m_attributeSet.SetBase(CommonAttributeIds.UltimateCharge, Math.Max(0, cur - ability.CostUltimateCharge));
            }

            if (ability.CooldownTurns > 0)
            {
                m_cooldowns[id] = ability.CooldownTurns;
            }

            ability.Activate(ctx);
            return true;
        }

        // -------- GE 应用 --------

        public void ApplyGameplayEffect(GameplayEffect effect, AbilitySystem source)
        {
            if (effect == null) return;

            // TargetRequired 检查
            if (effect.TargetRequired != null && !m_tags.MatchesQuery(effect.TargetRequired, null))
            {
                return;
            }

            // GrantedTags / RemovedTags
            for (int i = 0; i < effect.GrantedTags.Length; i++)
            {
                m_tags.AddTag(effect.GrantedTags[i]);
            }
            for (int i = 0; i < effect.RemovedTags.Length; i++)
            {
                m_tags.RemoveTag(effect.RemovedTags[i]);
            }

            switch (effect.DurationKind)
            {
                case EffectDurationKind.Instant:
                    // Instant：直接结算到 BaseValue 上
                    ApplyModifiersInstant(effect.Modifiers);
                    break;
                case EffectDurationKind.Duration:
                case EffectDurationKind.Infinite:
                    AddOrStackActiveEffect(effect, source?.OwnerId);
                    RecomputeAttributes();
                    break;
            }
        }

        /// <summary>
        /// 按 StackingPolicy 添加或聚合 ActiveEffect。
        /// - None: 直接新增一条
        /// - AggregateByEffectId: 找到同 EffectId 的实例 → StackCount+1（封顶 MaxStacks），刷新 RemainingTurns
        /// - AggregateBySource: 找到同 (EffectId, SourceUnitId) 的实例 → 同上
        /// </summary>
        private void AddOrStackActiveEffect(GameplayEffect effect, int? sourceUnitId)
        {
            if (effect.Stacking == StackingPolicy.None)
            {
                m_activeEffects.Add(new ActiveEffect(effect, sourceUnitId));
                return;
            }

            for (int i = 0; i < m_activeEffects.Count; i++)
            {
                ActiveEffect existing = m_activeEffects[i];
                if (existing.Effect.Id != effect.Id) continue;
                if (effect.Stacking == StackingPolicy.AggregateBySource && existing.SourceUnitId != sourceUnitId)
                {
                    continue;
                }

                if (existing.StackCount < effect.MaxStacks)
                {
                    existing.StackCount += 1;
                }

                // 刷新持续时间到 def.DurationTurns（GAS 通行：刷新到最大）
                if (effect.DurationKind == EffectDurationKind.Duration)
                {
                    existing.RemainingTurns = effect.DurationTurns;
                }
                return;
            }

            // 没找到同源实例 → 新增
            m_activeEffects.Add(new ActiveEffect(effect, sourceUnitId));
        }

        public bool RemoveActiveEffect(EffectId id)
        {
            for (int i = 0; i < m_activeEffects.Count; i++)
            {
                if (m_activeEffects[i].Effect.Id == id)
                {
                    ActiveEffect ae = m_activeEffects[i];
                    m_activeEffects.RemoveAt(i);
                    // RemovedTags 需要逆向，但 GrantedTags 反向移除——MVP 阶段保守不做（避免误移除其它来源的同 Tag）
                    // 后续接 Tag Source 来源链时再支持
                    RecomputeAttributes();
                    return true;
                }
            }
            return false;
        }

        private void ApplyModifiersInstant(IReadOnlyList<Modifier> modifiers)
        {
            for (int i = 0; i < modifiers.Count; i++)
            {
                Modifier mod = modifiers[i];
                int cur = m_attributeSet.GetBase(mod.Target);
                int next;
                switch (mod.Op)
                {
                    case ModifierOp.Add:
                        next = cur + mod.MagnitudeValue;
                        break;
                    case ModifierOp.MultiplyPercent:
                        next = (int)((long)cur * (100 + mod.MagnitudeValue) / 100);
                        break;
                    case ModifierOp.Override:
                        next = mod.MagnitudeValue;
                        break;
                    default:
                        next = cur;
                        break;
                }
                m_attributeSet.SetBase(mod.Target, next);
            }
            RecomputeAttributes();
        }

        public void RecomputeAttributes()
        {
            List<Modifier> all = new List<Modifier>();
            for (int i = 0; i < m_activeEffects.Count; i++)
            {
                ActiveEffect ae = m_activeEffects[i];
                IReadOnlyList<Modifier> mods = ae.Effect.Modifiers;
                int stack = ae.StackCount > 0 ? ae.StackCount : 1;
                for (int m = 0; m < mods.Count; m++)
                {
                    Modifier src = mods[m];
                    if (stack <= 1)
                    {
                        all.Add(src);
                    }
                    else
                    {
                        // StackCount > 1 → Add/MultiplyPercent 按倍数累乘；Override 不叠加
                        switch (src.Op)
                        {
                            case ModifierOp.Add:
                                all.Add(new Modifier(src.Target, src.Op, src.MagnitudeValue * stack));
                                break;
                            case ModifierOp.MultiplyPercent:
                                for (int s = 0; s < stack; s++)
                                {
                                    all.Add(src);
                                }
                                break;
                            case ModifierOp.Override:
                            default:
                                all.Add(src);
                                break;
                        }
                    }
                }
            }
            m_attributeSet.Recompute(all);
        }

        // -------- 回合推进 --------

        public void TickTurn()
        {
            // 冷却 -1
            if (m_cooldowns.Count > 0)
            {
                List<AbilityId> keys = new List<AbilityId>(m_cooldowns.Keys);
                for (int i = 0; i < keys.Count; i++)
                {
                    int v = m_cooldowns[keys[i]] - 1;
                    if (v <= 0) m_cooldowns.Remove(keys[i]);
                    else m_cooldowns[keys[i]] = v;
                }
            }

            // Periodic GE 触发（先处理周期性 modifier，再处理过期）
            for (int i = 0; i < m_activeEffects.Count; i++)
            {
                ActiveEffect ae = m_activeEffects[i];
                if (!ae.IsPeriodic) continue;
                ae.TurnsUntilNextTick -= 1;
                if (ae.TurnsUntilNextTick <= 0)
                {
                    int stack = ae.StackCount > 0 ? ae.StackCount : 1;
                    for (int s = 0; s < stack; s++)
                    {
                        ApplyModifiersInstant(ae.Effect.PeriodicModifiers);
                    }
                    ae.TurnsUntilNextTick = ae.Effect.PeriodTurns;
                }
            }

            // 持续 GE -1，到期清理
            bool dirty = false;
            for (int i = m_activeEffects.Count - 1; i >= 0; i--)
            {
                ActiveEffect ae = m_activeEffects[i];
                if (ae.IsInfinite) continue;
                ae.RemainingTurns -= 1;
                if (ae.IsExpired)
                {
                    m_activeEffects.RemoveAt(i);
                    dirty = true;
                }
            }
            if (dirty) RecomputeAttributes();
        }

        // -------- 便利方法 --------

        public bool IsAlive
        {
            get
            {
                if (!m_attributeSet.Has(CommonAttributeIds.Hp)) return true;
                return m_attributeSet.GetCurrent(CommonAttributeIds.Hp) > 0;
            }
        }
    }
}
