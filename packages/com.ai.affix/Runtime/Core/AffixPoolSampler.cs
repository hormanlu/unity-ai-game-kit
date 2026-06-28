using System;
using System.Collections.Generic;

namespace AI.Affix
{
    /// <summary>
    /// AffixPoolSampler 过滤器。AffixSamplerFilter 的 R2 超集：在原 Scope/Category/Kind/RankCap/IncludeZeroWeight 之外
    /// 增加品质曲线、等级区间、主词缀互斥（AffixGroupId）+ 附加互斥（MutexGroupIds）。
    ///
    /// 设计要点：
    /// - 与原 AffixSamplerFilter 解耦：原 filter 用于"词缀手册 / 起手词缀"等无品质语义场景；
    ///   这里专门用于"装备掉落"或"局内词缀刷新"等带品质曲线的场景。
    /// - 仍然 POCO + 字段公开赋值，不引入额外构造器/Builder，保持与现有风格一致。
    /// </summary>
    public sealed class AffixPoolSamplerFilter
    {
        public IReadOnlyList<AffixScope> Scopes;
        public IReadOnlyList<AffixCategory> Categories;
        public AffixKind? Kind;
        public int RankCap;
        public bool IncludeZeroWeight;

        /// <summary>词缀品质曲线（一次抽样的目标品质）。null = 不按品质过滤。</summary>
        public AffixQuality? Quality;

        /// <summary>装备 / 物品 / 角色等级，用于 [MinLevel, MaxLevel] 区间过滤。&lt;=0 = 不过滤。</summary>
        public int Level;

        /// <summary>是否启用主词缀互斥（同 AffixGroupId 只允许命中 1 条）。默认 true。</summary>
        public bool EnforceGroupMutex;

        public AffixPoolSamplerFilter()
        {
            Kind = AffixKind.Modifier;
            RankCap = 0;
            IncludeZeroWeight = false;
            EnforceGroupMutex = true;
        }
    }

    /// <summary>
    /// R2 词缀池抽样器。
    /// 区别于 <see cref="AffixSampler"/>（v0 起手词缀场景）：本类负责"装备掉落 / 局内随机词缀"，
    /// 接收品质曲线 + 等级 + 主词缀互斥规则，决定性纯整数 RNG。
    ///
    /// 抽样算法（伪码）：
    ///   候选 = registry 中所有 affix_def
    ///   - 通过 Scopes / Categories / Kind / RankCap / IncludeZeroWeight 过滤
    ///   - 通过 Quality 白名单（QualityWhitelist 为空视为不约束）过滤
    ///   - 通过 [MinLevel, MaxLevel] 区间过滤（端点 &lt;=0 视为不约束）
    ///   候选按 AffixId Ordinal 排序后，按 Weight 加权抽样：
    ///   - 已抽中者直接出列；其 AffixGroupId / MutexGroupIds 同样从候选剔除（强主词缀互斥）。
    ///   - 总权重为 0 时提前终止。
    /// </summary>
    public sealed class AffixPoolSampler
    {
        private readonly AffixDefRegistry m_registry;

        public AffixPoolSampler(AffixDefRegistry registry)
        {
            m_registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public IReadOnlyList<string> Sample(AffixPoolSamplerFilter filter, int count, int seed)
        {
            if (count <= 0) return Array.Empty<string>();

            List<AffixDef> candidates = CollectCandidates(filter);
            if (candidates.Count == 0) return Array.Empty<string>();

            int target = count < candidates.Count ? count : candidates.Count;
            List<string> result = new List<string>(target);
            HashSet<string> usedGroups = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> usedMutex = new HashSet<string>(StringComparer.Ordinal);

            uint state = unchecked((uint)seed) + 0x9E3779B9u;
            bool enforceMutex = filter == null || filter.EnforceGroupMutex;

            while (result.Count < target && candidates.Count > 0)
            {
                long totalWeight = 0;
                for (int i = 0; i < candidates.Count; i++)
                {
                    totalWeight += EffectiveWeight(candidates[i]);
                }
                if (totalWeight <= 0) break;

                state = NextRandom(state);
                long pick = (long)(state % (ulong)totalWeight);
                long acc = 0;
                int chosen = -1;
                for (int i = 0; i < candidates.Count; i++)
                {
                    acc += EffectiveWeight(candidates[i]);
                    if (pick < acc) { chosen = i; break; }
                }
                if (chosen < 0) chosen = candidates.Count - 1;

                AffixDef def = candidates[chosen];
                result.Add(def.AffixId);
                candidates.RemoveAt(chosen);

                if (enforceMutex)
                {
                    if (!string.IsNullOrEmpty(def.AffixGroupId)) usedGroups.Add(def.AffixGroupId);
                    if (def.MutexGroupIds != null)
                    {
                        for (int i = 0; i < def.MutexGroupIds.Length; i++)
                        {
                            string m = def.MutexGroupIds[i];
                            if (!string.IsNullOrEmpty(m)) usedMutex.Add(m);
                        }
                    }

                    // 剔除与已选条目互斥的剩余候选。
                    for (int i = candidates.Count - 1; i >= 0; i--)
                    {
                        AffixDef c = candidates[i];
                        if (!string.IsNullOrEmpty(c.AffixGroupId) && usedGroups.Contains(c.AffixGroupId))
                        {
                            candidates.RemoveAt(i);
                            continue;
                        }

                        if (c.MutexGroupIds == null || c.MutexGroupIds.Length == 0) continue;
                        for (int j = 0; j < c.MutexGroupIds.Length; j++)
                        {
                            string m = c.MutexGroupIds[j];
                            if (!string.IsNullOrEmpty(m) && usedMutex.Contains(m))
                            {
                                candidates.RemoveAt(i);
                                break;
                            }
                        }
                    }
                }
            }

            return result;
        }

        public IReadOnlyList<AffixDef> Enumerate(AffixPoolSamplerFilter filter)
        {
            return CollectCandidates(filter);
        }

        private List<AffixDef> CollectCandidates(AffixPoolSamplerFilter filter)
        {
            List<AffixDef> list = new List<AffixDef>();
            foreach (AffixDef def in m_registry.All())
            {
                if (def == null || string.IsNullOrEmpty(def.AffixId)) continue;
                if (!Match(def, filter)) continue;
                list.Add(def);
            }
            list.Sort(static (a, b) => string.CompareOrdinal(a.AffixId, b.AffixId));
            return list;
        }

        private static bool Match(AffixDef def, AffixPoolSamplerFilter filter)
        {
            if (filter == null) return def.Kind == AffixKind.Modifier && def.Weight > 0;

            if (filter.Kind.HasValue && def.Kind != filter.Kind.Value) return false;
            if (!filter.IncludeZeroWeight && def.Weight <= 0) return false;
            if (filter.RankCap > 0 && def.AffixRank > filter.RankCap) return false;

            if (filter.Scopes != null && filter.Scopes.Count > 0)
            {
                bool hit = false;
                for (int i = 0; i < filter.Scopes.Count; i++)
                    if (filter.Scopes[i] == def.Scope) { hit = true; break; }
                if (!hit) return false;
            }

            if (filter.Categories != null && filter.Categories.Count > 0)
            {
                bool hit = false;
                for (int i = 0; i < filter.Categories.Count; i++)
                    if (filter.Categories[i] == def.Category) { hit = true; break; }
                if (!hit) return false;
            }

            if (filter.Quality.HasValue && def.QualityWhitelist != null && def.QualityWhitelist.Length > 0)
            {
                bool hit = false;
                for (int i = 0; i < def.QualityWhitelist.Length; i++)
                    if (def.QualityWhitelist[i] == filter.Quality.Value) { hit = true; break; }
                if (!hit) return false;
            }

            if (filter.Level > 0)
            {
                if (def.MinLevel > 0 && filter.Level < def.MinLevel) return false;
                if (def.MaxLevel > 0 && filter.Level > def.MaxLevel) return false;
            }

            return true;
        }

        private static int EffectiveWeight(AffixDef def)
        {
            return def.Weight > 0 ? def.Weight : 1;
        }

        private static uint NextRandom(uint state)
        {
            unchecked
            {
                state += 0x9E3779B9u;
                uint z = state;
                z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
                z = (z ^ (z >> 13)) * 0xC2B2AE35u;
                z = z ^ (z >> 16);
                return z;
            }
        }
    }
}
