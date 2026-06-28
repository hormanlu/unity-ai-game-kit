using System;

namespace AI.Core.Subsystem
{
    [Flags]
    public enum AITickMode
    {
        None = 0,
        Update = 1 << 0,
        LateUpdate = 1 << 1,
        FixedUpdate = 1 << 2
    }
}
