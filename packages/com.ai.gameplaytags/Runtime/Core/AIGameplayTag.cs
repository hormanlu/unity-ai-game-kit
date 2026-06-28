using System;

namespace AI.GameplayTags
{
    public readonly struct AIGameplayTag : IEquatable<AIGameplayTag>
    {
        public static readonly AIGameplayTag Invalid = new AIGameplayTag(0);

        public AIGameplayTag(int id)
        {
            Id = id;
        }

        public int Id { get; }

        public bool IsValid => Id > 0;

        public bool Equals(AIGameplayTag other)
        {
            return Id == other.Id;
        }

        public override bool Equals(object obj)
        {
            return obj is AIGameplayTag other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Id;
        }

        public override string ToString()
        {
            return IsValid ? Id.ToString() : "Invalid";
        }

        public static bool operator ==(AIGameplayTag left, AIGameplayTag right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(AIGameplayTag left, AIGameplayTag right)
        {
            return !left.Equals(right);
        }
    }
}
