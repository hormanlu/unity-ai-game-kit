namespace AI.Event.Definitions
{
    public readonly struct AIEventSystemInitializedEvent
    {
        public AIEventSystemInitializedEvent(string subsystemName)
        {
            SubsystemName = subsystemName;
        }

        public string SubsystemName { get; }
    }

    public readonly struct AIEventSystemShutdownEvent
    {
        public AIEventSystemShutdownEvent(string subsystemName)
        {
            SubsystemName = subsystemName;
        }

        public string SubsystemName { get; }
    }
}
