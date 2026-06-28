using System;

namespace AI.Framework.UI
{
    public interface IUIScreenFactory
    {
        ScreenBase Create(Type screenType);
    }
}
