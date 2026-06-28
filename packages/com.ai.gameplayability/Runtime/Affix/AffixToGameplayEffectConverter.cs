using System.Collections.Generic;
using AI.Affix;
using AI.GameplayAbility;
using AI.GameplayTags;

namespace AI.GameplayAbility.AffixBridge
{
    /// <summary>
    /// AffixDef → GameplayEffect 转换器（v0）。
    /// - kind = Modifier 才转换；Trigger / AbilityReplace 返回 null，不抛异常
    /// - 一条 AffixDef → 一个 GE_Infinite，按 (ownerId, affixId, slot) 派生 EffectId
    /// - 仅 AttributeModify + Add / MultiplyPercent 入 Modifier；Override / 非法 AttributeId 跳过
    /// - SourceRequiredTags 非空 → 拼装 GE.TargetRequired（GAS Apply 路径检查的是 owner 自身 Tag，
    ///   这正好对应"低血时增伤 / 近战姿态时减伤"等 owner 自身条件加成）
    /// - TargetRequiredTags（受击对象 Tag）v0 不消费 —— 留给 v1 攻击 GE 通路
    /// - GrantedTags / RemovedTags 强制为空（v0 不允许，避免反向回退缺失）
    ///
    /// 详见 Docs/Technical/Framework/AffixSystem.md §4。
    /// </summary>
    public static class AffixToGameplayEffectConverter
    {
        /// <summary>
        /// 把单条 AffixDef 转换成 GE 实例。
        /// </summary>
        /// <param name="def">AffixDef 数据</param>
        /// <param name="ownerId">承载者整数 ID（与 EffectId 派生 / 重放哈希一致）</param>
        /// <param name="slot">挂载槽位（同 owner+affix_id+slot 唯一）</param>
        /// <returns>合法返回 GE；kind 不支持 / Effects 全空 / 全部含 Override → 返回 null</returns>
        public static GameplayEffect TryConvert(AffixDef def, int ownerId, int slot = 0)
        {
            if (def == null) return null;
            if (def.Kind != AffixKind.Modifier) return null;
            if (def.Effects == null || def.Effects.Count == 0) return null;

            List<Modifier> modifiers = new List<Modifier>(def.Effects.Count);
            List<AIGameplayTag> sourceTags = null;

            for (int i = 0; i < def.Effects.Count; i++)
            {
                AffixEffect eff = def.Effects[i];
                if (eff == null) continue;
                if (eff.EffectType != AffixEffectType.AttributeModify) continue;
                if (!eff.AttributeId.IsValid) continue;
                if (eff.Op == AffixModifierOp.Override) continue; // v0 禁用 Override

                modifiers.Add(new Modifier(ToGasAttributeId(eff.AttributeId), ToGasModifierOp(eff.Op), eff.Magnitude));

                if (eff.SourceRequiredTags != null && eff.SourceRequiredTags.Length > 0)
                {
                    if (sourceTags == null) sourceTags = new List<AIGameplayTag>();
                    for (int j = 0; j < eff.SourceRequiredTags.Length; j++)
                    {
                        sourceTags.Add(eff.SourceRequiredTags[j]);
                    }
                }
                // TargetRequiredTags 在 v0 不消费
            }

            if (modifiers.Count == 0) return null;

            AIGameplayTagQuery query = null;
            if (sourceTags != null && sourceTags.Count > 0)
            {
                query = new AIGameplayTagQuery(all: sourceTags.ToArray());
            }

            EffectId effectId = DeriveEffectId(ownerId, def.AffixId, slot);

            return new GameplayEffect(
                id: effectId,
                durationKind: EffectDurationKind.Infinite,
                durationTurns: 0,
                modifiers: modifiers,
                grantedTags: null,
                removedTags: null,
                targetRequired: query,
                cues: null);
        }

        /// <summary>
        /// 把 (ownerId, affixId, slot) 折叠成稳定 EffectId。
        /// FNV-1a 32bit；保留低 31bit 防止符号位干扰；EffectId(0) 为 Invalid，避撞为 1。
        /// </summary>
        public static EffectId DeriveEffectId(int ownerId, string affixId, int slot)
        {
            unchecked
            {
                const uint offset = 2166136261u;
                const uint prime = 16777619u;
                uint h = offset;

                h ^= (uint)ownerId;
                h *= prime;

                if (!string.IsNullOrEmpty(affixId))
                {
                    for (int i = 0; i < affixId.Length; i++)
                    {
                        h ^= affixId[i];
                        h *= prime;
                    }
                }

                h ^= (uint)slot;
                h *= prime;

                int id = (int)(h & 0x7FFFFFFFu);
                if (id == 0) id = 1;
                return new EffectId(id);
            }
        }

        private static AttributeId ToGasAttributeId(AffixAttributeId id)
        {
            return new AttributeId(id.Id);
        }

        private static ModifierOp ToGasModifierOp(AffixModifierOp op)
        {
            switch (op)
            {
                case AffixModifierOp.Add:
                    return ModifierOp.Add;
                case AffixModifierOp.MultiplyPercent:
                    return ModifierOp.MultiplyPercent;
                case AffixModifierOp.Override:
                    return ModifierOp.Override;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(op), op, "Unknown affix modifier op.");
            }
        }
    }
}
