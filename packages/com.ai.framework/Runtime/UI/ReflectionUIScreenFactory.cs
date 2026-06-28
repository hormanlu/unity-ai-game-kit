using System;

namespace AI.Framework.UI
{
    public sealed class ReflectionUIScreenFactory : IUIScreenFactory
    {
        public ScreenBase Create(Type screenType)
        {
            if (screenType == null)
            {
                throw new ArgumentNullException(nameof(screenType));
            }

            if (!typeof(ScreenBase).IsAssignableFrom(screenType))
            {
                throw new ArgumentException($"{screenType.FullName} must inherit ScreenBase.", nameof(screenType));
            }

            return (ScreenBase)Activator.CreateInstance(screenType);
        }
    }
}
