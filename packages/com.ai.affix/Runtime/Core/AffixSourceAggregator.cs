using System;
using System.Collections.Generic;

namespace AI.Affix
{
    /// <summary>
    /// 多 IAffixSource 的聚合器。只做顺序、去重和来源合并；source 异常、空 id 等数据错误必须 fail-fast。
    /// </summary>
    public sealed class AffixSourceAggregator
    {
        private readonly List<IAffixSource> m_sources = new List<IAffixSource>();

        public int SourceCount => m_sources.Count;

        public AffixSourceAggregator Add(IAffixSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            m_sources.Add(source);
            return this;
        }

        /// <summary>
        /// 把所有源的贡献按顺序 union 到给定列表（去重，保留首次出现位置）。
        /// 返回追加的条数，便于上层日志。
        /// </summary>
        public int AppendInto(AffixSourceContext context, IList<string> target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            int appended = 0;
            HashSet<string> seen = BuildSeenSet(target);

            for (int i = 0; i < m_sources.Count; i++)
            {
                IAffixSource source = m_sources[i];
                IReadOnlyList<string> contributed = source.CollectAffixIds(context);
                if (contributed == null) continue;
                for (int j = 0; j < contributed.Count; j++)
                {
                    string id = contributed[j];
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        throw new InvalidOperationException($"Affix source {source.GetType().Name} returned an empty affix id at index {j}.");
                    }

                    if (seen.Add(id))
                    {
                        target.Add(id);
                        appended++;
                    }
                }
            }
            return appended;
        }

        private static HashSet<string> BuildSeenSet(IList<string> existing)
        {
            HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < existing.Count; i++)
            {
                string s = existing[i];
                if (!string.IsNullOrEmpty(s)) set.Add(s);
            }
            return set;
        }
    }
}
