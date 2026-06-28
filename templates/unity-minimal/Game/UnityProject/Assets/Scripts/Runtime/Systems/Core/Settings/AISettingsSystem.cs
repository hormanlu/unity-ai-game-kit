using AI.Core.Subsystem;
using UnityEngine.Scripting;

namespace AI.Runtime
{
    [Preserve]
    [AISubsystemDependency(typeof(AILogSystem))]
    [AISubsystem(priority: -95, phase: AISubsystemPhase.Core)]
    public sealed class AISettingsSystem : AIGameInstanceSubsystem
    {
        public AIProjectSettings ProjectSettings { get; } = new AIProjectSettings();

        public AIUISettings UISettings => ProjectSettings.UI;

        public AIGameDataSettings GameDataSettings => ProjectSettings.GameData;

        protected override void OnInitialize()
        {
            AILogSystem.Current?.Info("Settings subsystem initialized with default GameKit settings.");
        }
    }
}
