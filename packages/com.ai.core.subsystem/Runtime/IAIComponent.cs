namespace AI.Core.Subsystem
{
    public interface IAIComponent
    {
        AISubsystemBase Subsystem { get; }

        AISubsystemContext Context { get; }

        bool IsInitialized { get; }

        bool IsPrimaryBinding { get; }
    }
}
