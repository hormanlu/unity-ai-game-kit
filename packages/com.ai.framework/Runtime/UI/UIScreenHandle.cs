using System;

namespace AI.Framework.UI
{
    public readonly struct UIScreenHandle : IEquatable<UIScreenHandle>
    {
        internal UIScreenHandle(int id, Type screenType)
        {
            Id = id;
            ScreenType = screenType;
        }

        public int Id { get; }

        public Type ScreenType { get; }

        public bool IsValid => Id > 0 && ScreenType != null;

        public bool Equals(UIScreenHandle other)
        {
            return Id == other.Id && ScreenType == other.ScreenType;
        }

        public override bool Equals(object obj)
        {
            return obj is UIScreenHandle other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Id * 397) ^ (ScreenType != null ? ScreenType.GetHashCode() : 0);
            }
        }
    }
}
