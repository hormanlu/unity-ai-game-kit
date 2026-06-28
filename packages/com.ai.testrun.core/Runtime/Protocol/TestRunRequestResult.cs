using System;

namespace AI.TestRun.Core
{
    [Serializable]
    public sealed class TestRunRequest
    {
        public string schema = TestRunProtocol.DefaultSchema;
        public string protocolVersion = TestRunProtocol.CurrentVersion;
        public string requestId;
        public string projectName;
        public TestRunExecutionMode executionMode;
        public string suite;
        public string target;
        public int timeoutMs;
        public TestRunStepRequest[] steps;
    }

    [Serializable]
    public sealed class TestRunResult
    {
        public string schema = TestRunProtocol.ResultSchema;
        public string protocolVersion = TestRunProtocol.CurrentVersion;
        public string requestId;
        public string projectName;
        public string suite;
        public string target;
        public TestRunExecutionMode executionMode;
        public TestRunStatus status;
        public string message;
        public TestRunSummary summary;
        public TestRunStepResult[] steps;
        public TestRunArtifactRef[] artifacts;
        public string startedAtUtc;
        public string finishedAtUtc;
    }
}
