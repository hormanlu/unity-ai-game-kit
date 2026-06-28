using System.Collections.Generic;

namespace AI.Core.Subsystem
{
    public interface IAISubsystem
    {
        string SubsystemName { get; }

        int Priority { get; }

        bool AutoInitialize { get; }

        bool IsInitialized { get; }

        bool IsStarted { get; }

        AISubsystemPhase Phase { get; }

        AITickMode TickMode { get; }

        IReadOnlyList<AIComponentBase> Components { get; }
    }
}
