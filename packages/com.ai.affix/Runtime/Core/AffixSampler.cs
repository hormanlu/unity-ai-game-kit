using System;
using System.Collections.Generic;

namespace AI.Affix
{
    /// <summary>
    /// 词缀池抽样过滤器。null 字段视为不约束。
    /// 详见 Docs/Technical/Framework/AffixSystem.md §11（词缀池抽样器）。
    /// </summary>
    public sealed class AffixSamplerFilter
    {
        /// <summary>允许的 Scope 集合（null 或空 = 不约束）。</summary>
        public IReadOnlyList<AffixScope> Scopes;

        /// <summary>允许的 Category 集合（null 或空 = 不约束）。</summary>
        public IReadOnlyList<AffixCategory> Categories;

        /// <summary>仅允许的 Kind（null = 不约束；建议生产配 Modifier，跳过 v1 的 Trigger / AbilityReplace）。</summary>
        public AffixKind? Kind;

        /// <summary>AffixRank 上限（包含；&lt;=0 = 不约束）。</summary>
        public int RankCap;

        /// <summary>权重 0 是否参与抽样：默认 false（剔除占位词缀）。</summary>
        public bool IncludeZeroWeight;

        public AffixSamplerFilter()
        {
            Kind = AffixKind.Modifier;
            RankCap = 0;
            IncludeZeroWeight = false;
        }
    }

    /// <summary>
    /// AffixDef 池化抽样器。
    /// - 输入：<see cref="AffixDefRegistry"/> + <see cref="AffixSamplerFilter"/> + 数量 + 整数 seed。
    /// - 输出：按 <see cref="AffixDef.Weight"/> 加权抽样的 affix_id 列表（顺序保留 = 抽出顺序）。
    /// - 决定性：同 seed + 同 Registry + 同 Filter → 同结果（基于内部稳定排序的候选列表 + 自实现 LCG）。
    /// - 去重：抽中的 affix_id 不再回到候选；count &gt; 候选数时尽力抽满后停。
    /// - 不依赖 UnityEngine.Random / System.Random，避免跨平台 / 跨 .NET 版本结果漂移。
    /// </summary>
    public sealed class AffixSampler
    {
        private readonly AffixDefRegistry m_registry;

        public AffixSampler(AffixDefRegistry registry)
        {
            m_registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        /// <summary>
        /// 按 filter 与 seed 抽 count 条 affix_id。count &lt;= 0 返回空列表。
        /// </summary>
        public IReadOnlyList<string> Sample(AffixSamplerFilter filter, int count, int seed)
        {
            if (count <= 0) return Array.Empty<string>();

            List<AffixDef> candidates = CollectCandidates(filter);
            if (candidates.Count == 0) return Array.Empty<string>();

            int target = count < candidates.Count ? count : candidates.Count;
            List<string> result = new List<string>(target);

            // SplitMix32 风格的整数 hash，决定性、跨平台一致、低位混合好。
            uint state = unchecked((uint)seed) + 0x9E3779B9u;

            // 用 List 移除已抽中项，候选规模一般 < 100，O(n^2) 可接受。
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
                    if (pick < acc)
                    {
                        chosen = i;
                        break;
                    }
                }
                if (chosen < 0) chosen = candidates.Count - 1;

                result.Add(candidates[chosen].AffixId);
                candidates.RemoveAt(chosen);
            }

            return result;
        }

        /// <summary>
        /// 仅枚举命中 filter 的候选词缀（不消费 seed），用于 UI 词缀手册 / 单测断言。
        /// 返回稳定排序结果（按 AffixId Ordinal 升序）。
        /// </summary>
        public IReadOnlyList<AffixDef> Enumerate(AffixSamplerFilter filter)
        {
            return CollectCandidates(filter);
        }

        private List<AffixDef> CollectCandidates(AffixSamplerFilter filter)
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

        private static bool Match(AffixDef def, AffixSamplerFilter filter)
        {
            if (filter == null) return def.Kind == AffixKind.Modifier && def.Weight > 0;

            if (filter.Kind.HasValue && def.Kind != filter.Kind.Value) return false;
            if (!filter.IncludeZeroWeight && def.Weight <= 0) return false;
            if (filter.RankCap > 0 && def.AffixRank > filter.RankCap) return false;

            if (filter.Scopes != null && filter.Scopes.Count > 0)
            {
                bool hit = false;
                for (int i = 0; i < filter.Scopes.Count; i++)
                {
                    if (filter.Scopes[i] == def.Scope) { hit = true; break; }
                }
                if (!hit) return false;
            }

            if (filter.Categories != null && filter.Categories.Count > 0)
            {
                bool hit = false;
                for (int i = 0; i < filter.Categories.Count; i++)
                {
                    if (filter.Categories[i] == def.Category) { hit = true; break; }
                }
                if (!hit) return false;
            }

            return true;
        }

        private static int EffectiveWeight(AffixDef def)
        {
            return def.Weight > 0 ? def.Weight : 1;
        }

        /// <summary>
        /// SplitMix32 风格 hash：state += golden ratio 后做 xor-shift-multiply 链。
        /// 用于把 LCG 推进的 state 混合成低位质量好的整数。
        /// </summary>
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
