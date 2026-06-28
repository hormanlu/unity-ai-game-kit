using System;
using System.Collections.Generic;

namespace AI.Affix
{
    /// <summary>
    /// 词缀 Buff/Debuff 变异器。
    ///
    /// 职责（R2 范围）：
    /// - <see cref="ApplyStack"/>：处理"叠层规则"——给定已有 Affix 列表 + 新 affix_id，按规则合并：
    ///   1) 同 AffixId 命中 → 叠层数 +1，叠层不超过 def.RankCap（&lt;=0 视为不限）。
    ///   2) 命中反向词缀（buff↔debuff，通过 AffixDef.IsPositive + ReverseAffixId 配对）→
    ///      叠层互抵：双方各 -1；都归零则全部移除。
    ///   3) 都不满足 → 作为新条目加入。
    /// - <see cref="MergeDuration"/>：处理"时长合并"——对同一 affix_id 的多次"赋时长"调用
    ///   按 <see cref="DurationMergeMode"/> 合并（Max / Sum / Refresh）。
    /// - <see cref="Reverse"/>：返回 affix_id 的反向词缀 id（如果配置了）；用于"反向词缀互转"
    ///   场景下游主动获取镜像词缀。
    ///
    /// 设计注意：
    /// - 数据结构纯 POCO，方便 BattleSession / 装备模块复用，不绑死 Unity 生命周期。
    /// - 依赖 <see cref="AffixDefRegistry"/> 解析 def；def 缺失是数据错误，必须 fail-fast。
    /// </summary>
    public sealed class AffixBuffMutator
    {
        private readonly AffixDefRegistry m_registry;

        public AffixBuffMutator(AffixDefRegistry registry)
        {
            m_registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        /// <summary>
        /// 把新 affix 应用到当前层栈。返回最终条目列表（新对象，不修改入参）。
        /// </summary>
        public List<AffixStackEntry> ApplyStack(IReadOnlyList<AffixStackEntry> current, string newAffixId)
        {
            List<AffixStackEntry> result = current != null
                ? new List<AffixStackEntry>(current)
                : new List<AffixStackEntry>();
            if (string.IsNullOrWhiteSpace(newAffixId)) throw new ArgumentException("Affix id is required.", nameof(newAffixId));

            AffixDef newDef = RequireDef(newAffixId);

            // 1) 同 id 叠层
            for (int i = 0; i < result.Count; i++)
            {
                if (string.Equals(result[i].AffixId, newAffixId, StringComparison.Ordinal))
                {
                    int cap = newDef.RankCap > 0 ? newDef.RankCap : int.MaxValue;
                    AffixStackEntry e = result[i];
                    e.Stacks = Math.Min(e.Stacks + 1, cap);
                    result[i] = e;
                    return result;
                }
            }

            // 2) 反向词缀互抵
            string reverseId = newDef.ReverseAffixId;
            if (!string.IsNullOrEmpty(reverseId))
            {
                for (int i = 0; i < result.Count; i++)
                {
                    if (string.Equals(result[i].AffixId, reverseId, StringComparison.Ordinal))
                    {
                        AffixStackEntry e = result[i];
                        e.Stacks -= 1;
                        if (e.Stacks <= 0) result.RemoveAt(i);
                        else result[i] = e;
                        return result; // 互抵不引入新条目
                    }
                }
            }

            // 3) 新条目
            result.Add(new AffixStackEntry
            {
                AffixId = newAffixId,
                Stacks = 1,
                DurationTurns = Math.Max(0, newDef.MinLevel),
                IsPositive = newDef.IsPositive
            });
            return result;
        }

        /// <summary>
        /// 时长合并：把"加 affixId 时长 newDuration"按 mode 合并到当前条目；不存在则忽略。
        /// 返回合并后的列表（不改入参）。
        /// </summary>
        public List<AffixStackEntry> MergeDuration(IReadOnlyList<AffixStackEntry> current, string affixId, int newDuration, DurationMergeMode mode)
        {
            List<AffixStackEntry> result = current != null
                ? new List<AffixStackEntry>(current)
                : new List<AffixStackEntry>();
            if (string.IsNullOrWhiteSpace(affixId)) throw new ArgumentException("Affix id is required.", nameof(affixId));
            if (newDuration < 0) throw new ArgumentOutOfRangeException(nameof(newDuration), "Duration must be non-negative.");
            RequireDef(affixId);

            for (int i = 0; i < result.Count; i++)
            {
                if (!string.Equals(result[i].AffixId, affixId, StringComparison.Ordinal)) continue;
                AffixStackEntry e = result[i];
                switch (mode)
                {
                    case DurationMergeMode.Max:
                        e.DurationTurns = Math.Max(e.DurationTurns, newDuration);
                        break;
                    case DurationMergeMode.Sum:
                        e.DurationTurns = e.DurationTurns + newDuration;
                        break;
                    case DurationMergeMode.Refresh:
                        e.DurationTurns = newDuration;
                        break;
                }
                result[i] = e;
                return result;
            }
            throw new InvalidOperationException($"Cannot merge duration because affix is not in the current stack: {affixId}");
        }

        /// <summary>给定 affix_id，返回其镜像反向 affix_id；未配置则返回 null。</summary>
        public string Reverse(string affixId)
        {
            if (string.IsNullOrWhiteSpace(affixId)) throw new ArgumentException("Affix id is required.", nameof(affixId));
            AffixDef def = RequireDef(affixId);
            return string.IsNullOrEmpty(def.ReverseAffixId) ? null : def.ReverseAffixId;
        }

        private AffixDef RequireDef(string affixId)
        {
            if (!m_registry.TryGet(affixId, out AffixDef def) || def == null)
            {
                throw new InvalidOperationException($"AffixDef not found: {affixId}");
            }

            return def;
        }
    }

    /// <summary>
    /// Buff/Debuff 栈条目。AffixBuffMutator 维护的最小数据单元。
    /// </summary>
    public struct AffixStackEntry
    {
        public string AffixId;
        public int Stacks;
        public int DurationTurns;
        public bool IsPositive;
    }

    /// <summary>时长合并方式。</summary>
    public enum DurationMergeMode
    {
        Max = 0,
        Sum = 1,
        Refresh = 2
    }
}
