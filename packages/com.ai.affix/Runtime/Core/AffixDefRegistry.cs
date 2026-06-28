using System;
using System.Collections.Generic;

namespace AI.Affix
{
    /// <summary>
    /// AffixDef 运行时注册表（id → AffixDef）。
    /// 纯内存字典，由上层系统从 proto/yaml/外部生成器构建。
    /// 不持有 GAS 或业务系统引用，便于跨运行上下文共享同一份只读表。
    /// </summary>
    public sealed class AffixDefRegistry
    {
        private readonly Dictionary<string, AffixDef> m_byId = new Dictionary<string, AffixDef>(StringComparer.Ordinal);

        public int Count => m_byId.Count;

        /// <summary>
        /// 注册一条 AffixDef。AffixId 为空或重复时抛异常，强制启动期就暴露数据冲突。
        /// </summary>
        public void Register(AffixDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (string.IsNullOrWhiteSpace(def.AffixId))
                throw new ArgumentException("AffixDef.AffixId 不能为空", nameof(def));
            if (m_byId.ContainsKey(def.AffixId))
                throw new ArgumentException($"AffixDef.AffixId 重复注册：{def.AffixId}", nameof(def));
            m_byId.Add(def.AffixId, def);
        }

        /// <summary>批量注册，遇错立即终止，不做部分回滚（启动期数据问题应直接 fail-fast）。</summary>
        public void RegisterAll(IEnumerable<AffixDef> defs)
        {
            if (defs == null) throw new ArgumentNullException(nameof(defs));
            foreach (AffixDef def in defs)
            {
                Register(def);
            }
        }

        public bool TryGet(string affixId, out AffixDef def)
        {
            if (string.IsNullOrWhiteSpace(affixId))
            {
                def = null;
                return false;
            }
            return m_byId.TryGetValue(affixId, out def);
        }

        public bool Contains(string affixId)
        {
            return !string.IsNullOrWhiteSpace(affixId) && m_byId.ContainsKey(affixId);
        }

        public IEnumerable<AffixDef> All()
        {
            return m_byId.Values;
        }
    }
}
