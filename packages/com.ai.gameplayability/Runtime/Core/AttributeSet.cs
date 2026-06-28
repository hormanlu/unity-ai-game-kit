using System;
using System.Collections.Generic;

namespace AI.GameplayAbility
{
    /// <summary>
    /// 战斗对象的属性集合。按 AttributeId 索引。
    /// 不允许浮点（破坏可重放）。所有数值整数。
    /// </summary>
    public sealed class AttributeSet
    {
        private readonly Dictionary<AttributeId, Attribute> m_attributes = new Dictionary<AttributeId, Attribute>();

        public int Count => m_attributes.Count;

        public IReadOnlyDictionary<AttributeId, Attribute> Attributes => m_attributes;

        public bool Has(AttributeId id) => m_attributes.ContainsKey(id);

        public Attribute Get(AttributeId id)
        {
            return m_attributes.TryGetValue(id, out Attribute attr) ? attr : default;
        }

        public int GetCurrent(AttributeId id)
        {
            return m_attributes.TryGetValue(id, out Attribute attr) ? attr.CurrentValue : 0;
        }

        public int GetBase(AttributeId id)
        {
            return m_attributes.TryGetValue(id, out Attribute attr) ? attr.BaseValue : 0;
        }

        public void Define(AttributeId id, Attribute attribute)
        {
            if (!id.IsValid)
            {
                throw new ArgumentException("AttributeId must be valid", nameof(id));
            }

            m_attributes[id] = attribute;
        }

        public void SetBase(AttributeId id, int value)
        {
            if (!m_attributes.TryGetValue(id, out Attribute attr))
            {
                throw new InvalidOperationException($"Attribute {id} not defined");
            }

            attr.SetBase(value);
            attr.SetCurrent(value);
            m_attributes[id] = attr;
        }

        public void SetCurrent(AttributeId id, int value)
        {
            if (!m_attributes.TryGetValue(id, out Attribute attr))
            {
                throw new InvalidOperationException($"Attribute {id} not defined");
            }

            attr.SetCurrent(value);
            m_attributes[id] = attr;
        }

        /// <summary>
        /// 从一组 Modifier 列表重算所有 CurrentValue。GE 列表变化时调用。
        /// 求值顺序：Override > Add > MultiplyPercent。
        ///
        /// 关于 MultiplyPercent：按 mod 注册顺序 **逐条乘**（GAS 通行语义），
        /// 不是"先求和后一次乘"。两条 +5% 等价于 ×1.05×1.05 = ×1.1025
        /// （整数运算下，每一步独立做 (100+pct)/100 整除，会有 1~2 点截断误差，
        /// 这是有意为之以保留整数确定性 / 重放可重现）。
        /// 顺序由 Modifier 列表本身决定（ActiveEffect 注册顺序）。
        /// </summary>
        public void Recompute(IReadOnlyList<Modifier> activeModifiers)
        {
            // 收集到字典：attributeId -> (overrideValue?, addSum, ordered MultPercents)
            Dictionary<AttributeId, ModifierAccumulator> agg = new Dictionary<AttributeId, ModifierAccumulator>();

            if (activeModifiers != null)
            {
                for (int i = 0; i < activeModifiers.Count; i++)
                {
                    Modifier mod = activeModifiers[i];
                    if (!agg.TryGetValue(mod.Target, out ModifierAccumulator acc))
                    {
                        acc = new ModifierAccumulator();
                    }

                    switch (mod.Op)
                    {
                        case ModifierOp.Override:
                            acc.HasOverride = true;
                            acc.OverrideValue = mod.MagnitudeValue;
                            break;
                        case ModifierOp.Add:
                            acc.AddSum += mod.MagnitudeValue;
                            break;
                        case ModifierOp.MultiplyPercent:
                            if (acc.MultPercents == null)
                            {
                                acc.MultPercents = new List<int>(2);
                            }
                            acc.MultPercents.Add(mod.MagnitudeValue);
                            break;
                    }

                    agg[mod.Target] = acc;
                }
            }

            // 对每个属性重算
            List<AttributeId> ids = new List<AttributeId>(m_attributes.Keys);
            for (int i = 0; i < ids.Count; i++)
            {
                AttributeId id = ids[i];
                Attribute attr = m_attributes[id];
                int target;
                if (agg.TryGetValue(id, out ModifierAccumulator acc))
                {
                    long current = acc.HasOverride ? acc.OverrideValue : attr.BaseValue + acc.AddSum;
                    if (acc.MultPercents != null)
                    {
                        for (int k = 0; k < acc.MultPercents.Count; k++)
                        {
                            // 每一步独立整除，保留整数确定性
                            current = current * (100 + acc.MultPercents[k]) / 100;
                        }
                    }
                    target = (int)current;
                }
                else
                {
                    target = attr.BaseValue;
                }

                attr.SetCurrent(target);
                m_attributes[id] = attr;
            }
        }

        private struct ModifierAccumulator
        {
            public bool HasOverride;
            public int OverrideValue;
            public int AddSum;
            public List<int> MultPercents; // 按 Modifier 列表顺序保存，逐条乘
        }
    }
}
