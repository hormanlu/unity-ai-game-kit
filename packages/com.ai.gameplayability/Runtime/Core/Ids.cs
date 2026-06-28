using System;

namespace AI.GameplayAbility
{
    /// <summary>
    /// 能力定义 ID。配表 (ability_def_table) 时映射为字符串。
    /// </summary>
    public readonly struct AbilityId : IEquatable<AbilityId>
    {
        public static readonly AbilityId Invalid = new AbilityId(0);

        public AbilityId(int id) { Id = id; }
        public int Id { get; }
        public bool IsValid => Id > 0;
        public bool Equals(AbilityId other) => Id == other.Id;
        public override bool Equals(object obj) => obj is AbilityId other && Equals(other);
        public override int GetHashCode() => Id;
        public override string ToString() => IsValid ? Id.ToString() : "Invalid";
        public static bool operator ==(AbilityId a, AbilityId b) => a.Equals(b);
        public static bool operator !=(AbilityId a, AbilityId b) => !a.Equals(b);
    }

    public readonly struct EffectId : IEquatable<EffectId>
    {
        public static readonly EffectId Invalid = new EffectId(0);

        public EffectId(int id) { Id = id; }
        public int Id { get; }
        public bool IsValid => Id > 0;
        public bool Equals(EffectId other) => Id == other.Id;
        public override bool Equals(object obj) => obj is EffectId other && Equals(other);
        public override int GetHashCode() => Id;
        public override string ToString() => IsValid ? Id.ToString() : "Invalid";
        public static bool operator ==(EffectId a, EffectId b) => a.Equals(b);
        public static bool operator !=(EffectId a, EffectId b) => !a.Equals(b);
    }

    public readonly struct CueId : IEquatable<CueId>
    {
        public static readonly CueId Invalid = new CueId(0);

        public CueId(int id) { Id = id; }
        public int Id { get; }
        public bool IsValid => Id > 0;
        public bool Equals(CueId other) => Id == other.Id;
        public override bool Equals(object obj) => obj is CueId other && Equals(other);
        public override int GetHashCode() => Id;
        public override string ToString() => IsValid ? Id.ToString() : "Invalid";
        public static bool operator ==(CueId a, CueId b) => a.Equals(b);
        public static bool operator !=(CueId a, CueId b) => !a.Equals(b);
    }
}
