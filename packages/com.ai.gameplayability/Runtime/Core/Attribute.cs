using System;

namespace AI.GameplayAbility
{
    /// <summary>
    /// 属性 ID。整数化，避免运行时字符串比较开销。配表 (attribute_def_table) 时映射为字符串。
    /// </summary>
    public readonly struct AttributeId : IEquatable<AttributeId>
    {
        public static readonly AttributeId Invalid = new AttributeId(0);

        public AttributeId(int id)
        {
            Id = id;
        }

        public int Id { get; }

        public bool IsValid => Id > 0;

        public bool Equals(AttributeId other) => Id == other.Id;
        public override bool Equals(object obj) => obj is AttributeId other && Equals(other);
        public override int GetHashCode() => Id;
        public override string ToString() => IsValid ? Id.ToString() : "Invalid";
        public static bool operator ==(AttributeId a, AttributeId b) => a.Equals(b);
        public static bool operator !=(AttributeId a, AttributeId b) => !a.Equals(b);
    }

    /// <summary>
    /// 单个属性。整数化（避免浮点破坏可重放）。BaseValue 由持久来源（hero_def / 等级 / 装备）写入；
    /// CurrentValue 由 GE Modifier 列表重算后产生，不在每帧累加。
    /// </summary>
    [Serializable]
    public struct Attribute
    {
        public int BaseValue;
        public int CurrentValue;
        public int MinClamp;
        public int MaxClamp;

        public Attribute(int baseValue, int minClamp = int.MinValue, int maxClamp = int.MaxValue)
        {
            BaseValue = Clamp(baseValue, minClamp, maxClamp);
            CurrentValue = BaseValue;
            MinClamp = minClamp;
            MaxClamp = maxClamp;
        }

        public void SetBase(int value)
        {
            BaseValue = Clamp(value, MinClamp, MaxClamp);
        }

        public void SetCurrent(int value)
        {
            CurrentValue = Clamp(value, MinClamp, MaxClamp);
        }

        public static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
