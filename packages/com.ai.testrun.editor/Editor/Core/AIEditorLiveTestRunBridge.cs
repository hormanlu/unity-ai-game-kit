using AI.TestRun.Core;

namespace AI.TestRun.Editor
{
    public static class AIEditorLiveTestRunBridge
    {
        public static string RunRequestFile(string requestPath, string resultPath)
        {
            TestRunRequest request = AIEditorTestRunJson.Read<TestRunRequest>(requestPath);
            AIEditorTestRunContext context = new AIEditorTestRunContext(resultPath);
            TestRunResult result = AIEditorTestRunRequestExecutor.Execute(request, context);
            AIEditorTestRunRequestExecutor.WriteResultFiles(resultPath, result);
            if (result.status != TestRunStatus.Passed)
            {
                throw new System.InvalidOperationException($"TestRun request failed: {result.message}");
            }

            return $"TestRun request passed: total={result.summary.total} passed={result.summary.passed} failed={result.summary.failed}";
        }
    }
}
