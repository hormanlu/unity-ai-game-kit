using System;

namespace AI.Runtime
{
    [Serializable]
    public sealed class AIProjectSettings
    {
        public AIUISettings UI { get; } = new AIUISettings();

        public AIGameDataSettings GameData { get; } = new AIGameDataSettings();
    }
}
