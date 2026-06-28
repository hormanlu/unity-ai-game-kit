using AI.Core.Subsystem;
using UnityEngine;
using UnityEngine.Scripting;

namespace AI.Runtime
{
    [Preserve]
    [AISubsystem(priority: -100, phase: AISubsystemPhase.Core)]
    public sealed class AILogSystem : AIGameInstanceSubsystem
    {
        public static AILogSystem Current => AISubsystemRuntime.GetSystem<AILogSystem>();

        public void Info(string message) => Debug.Log(Format(message));

        public void Warning(string message) => Debug.LogWarning(Format(message));

        public void Error(string message) => Debug.LogError(Format(message));

        private static string Format(string message) => $"[GameKit] {message}";
    }
}
