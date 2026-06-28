using System;

namespace AI.TestRun.Core
{
    public static class TestRunProtocol
    {
        public const string CurrentVersion = "0.1.0";
        public const string DefaultSchema = "ai.testrun.request";
        public const string ResultSchema = "ai.testrun.result";
    }

    [Serializable]
    public enum TestRunStatus
    {
        Unknown = 0,
        Pending = 1,
        Running = 2,
        Passed = 3,
        Failed = 4,
        Skipped = 5,
        Error = 6,
        Cancelled = 7
    }

    [Serializable]
    public enum TestRunExecutionMode
    {
        Unspecified = 0,
        BatchMode = 1,
        LiveEditor = 2,
        RuntimeFast = 3,
        RuntimeVisual = 4
    }

    [Serializable]
    public enum TestRunArtifactKind
    {
        Unknown = 0,
        Xml = 1,
        Json = 2,
        Log = 3,
        Screenshot = 4,
        ScreenshotSequence = 5,
        Video = 6,
        Timeline = 7,
        Snapshot = 8
    }
}
