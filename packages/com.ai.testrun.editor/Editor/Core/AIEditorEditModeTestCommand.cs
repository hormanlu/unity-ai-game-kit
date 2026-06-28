using System;
using System.IO;
using System.Security;
using System.Text;
using System.Threading;
using AI.TestRun.Core;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace AI.TestRun.Editor
{
    public static class AIEditorEditModeTestCommand
    {
        private const string DefaultTestAssemblyName = "AI.TestRun.Tests";
        private const string AssemblyNameArg = "-aiTestAssembly";
        private const string RequestPathArg = "-aiTestRequest";
        private const string ResultPathArg = "-aiTestResults";
        private const string StatusPathArg = "-aiTestStatus";

        public static void Run()
        {
            using BatchStatusHeartbeat status = BatchStatusHeartbeat.FromCommandLine();
            status.SetPhase("ExecuteMethodEntered", "AIEditorEditModeTestCommand.Run entered.");

            try
            {
                string requestPath = GetCommandLineArg(RequestPathArg);
                bool hasAssemblyArg = !string.IsNullOrWhiteSpace(GetCommandLineArg(AssemblyNameArg));
                if (string.IsNullOrWhiteSpace(requestPath) && !hasAssemblyArg)
                {
                    requestPath = ResolveDefaultRequestPath();
                }

                if (!string.IsNullOrWhiteSpace(requestPath))
                {
                    RunRequest(requestPath, status);
                    return;
                }

                string assemblyName = ResolveAssemblyName();
                string resultPath = ResolveResultPath();
                Directory.CreateDirectory(Path.GetDirectoryName(resultPath));

                ResultCallbacks callbacks = new ResultCallbacks(status);
                TestRunnerApi api = ScriptableObject.CreateInstance<TestRunnerApi>();
                api.RegisterCallbacks(callbacks);

                ExecutionSettings settings = new ExecutionSettings(new Filter
                {
                    testMode = TestMode.EditMode,
                    assemblyNames = new[] { assemblyName }
                })
                {
                    runSynchronously = true
                };

                status.SetPhase("TestRunning", $"Running EditMode assembly {assemblyName}.");
                Debug.Log($"[AIEditorEditModeTestCommand] Running {assemblyName} -> {resultPath}");
                api.Execute(settings);
                api.UnregisterCallbacks(callbacks);
                UnityEngine.Object.DestroyImmediate(api);

                if (callbacks.Result == null)
                {
                    status.SetPhase("ResultWriting", "Writing failed zero-result XML.");
                    File.WriteAllText(resultPath, "<test-run result=\"Failed\" total=\"0\" passed=\"0\" failed=\"1\"><failure><message>Test Runner did not return a result.</message></failure></test-run>");
                    status.SetPhase("ResultWritten", "Failed zero-result XML written.");
                    status.Stop();
                    ExitIfBatchMode(1);
                    return;
                }

                status.SetPhase("ResultWriting", "Writing Unity Test Runner result files.");
                WriteResultXml(callbacks.Result, resultPath);
                WriteResultJson(callbacks.Result, resultPath, assemblyName);
                int exitCode = callbacks.Result.FailCount > 0 ? 1 : 0;
                status.SetPhase(exitCode == 0 ? "Completed" : "Failed", $"EditMode assembly finished with exitCode={exitCode}.");
                Debug.Log($"[AIEditorEditModeTestCommand] Finished total={GetTotal(callbacks.Result)} passed={callbacks.Result.PassCount} failed={callbacks.Result.FailCount} skipped={callbacks.Result.SkipCount} inconclusive={callbacks.Result.InconclusiveCount}");
                status.Stop();
                ExitIfBatchMode(exitCode);
            }
            catch (Exception ex)
            {
                status.SetPhase("Failed", ex.GetType().Name + ": " + ex.Message);
                status.Stop();
                throw;
            }
        }

        private static void RunRequest(string requestPath, BatchStatusHeartbeat status)
        {
            string resultPath = ResolveResultPath();
            Directory.CreateDirectory(Path.GetDirectoryName(resultPath));
            TestRunRequest request = AIEditorTestRunJson.Read<TestRunRequest>(Path.GetFullPath(requestPath));
            if (AIEditorRecordService.TryRunAsyncBatchRequest(request, resultPath))
            {
                status.SetPhase("AsyncRequestScheduled", $"Async video capture request scheduled: {request.requestId}");
                Debug.Log($"[AIEditorEditModeTestCommand] Async video capture request scheduled: {request.requestId}");
                status.Stop();
                return;
            }

            status.SetPhase("RequestRunning", $"Running request {request.requestId}.");
            TestRunResult result = AIEditorTestRunRequestExecutor.Execute(request, new AIEditorTestRunContext(resultPath));
            status.SetPhase("ResultWriting", $"Writing request result {request.requestId}.");
            AIEditorTestRunRequestExecutor.WriteResultFiles(resultPath, result);
            int exitCode = result.status == TestRunStatus.Passed ? 0 : 1;
            status.SetPhase(exitCode == 0 ? "Completed" : "Failed", $"Request {request.requestId} finished with exitCode={exitCode}.");
            Debug.Log($"[AIEditorEditModeTestCommand] Request {request.requestId} finished status={result.status} total={result.summary?.total ?? 0} failed={result.summary?.failed ?? 0}");
            status.Stop();
            ExitIfBatchMode(exitCode);
        }

        private static string ResolveAssemblyName()
        {
            string fromArgs = GetCommandLineArg(AssemblyNameArg);
            return string.IsNullOrWhiteSpace(fromArgs) ? DefaultTestAssemblyName : fromArgs;
        }

        private static string ResolveDefaultRequestPath()
        {
            string path = Path.GetFullPath(Path.Combine(
                Application.dataPath,
                "../../../Docs/Data/TestRun/Framework/testrun-package-smoke.json"));
            return File.Exists(path) ? path : string.Empty;
        }

        private static string ResolveResultPath()
        {
            string fromArgs = GetCommandLineArg(ResultPathArg);
            if (!string.IsNullOrWhiteSpace(fromArgs))
            {
                return Path.GetFullPath(fromArgs);
            }

            return Path.GetFullPath(Path.Combine(Application.dataPath, "../../Generated/TestRunEditModeResults.xml"));
        }

        private static string GetCommandLineArg(string key)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return null;
        }

        private static void WriteResultXml(ITestResultAdaptor result, string resultPath)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            builder.Append("<test-run");
            AppendAttribute(builder, "name", result.Name);
            AppendAttribute(builder, "fullname", result.FullName);
            AppendAttribute(builder, "result", result.ResultState);
            AppendAttribute(builder, "total", GetTotal(result).ToString());
            AppendAttribute(builder, "passed", result.PassCount.ToString());
            AppendAttribute(builder, "failed", result.FailCount.ToString());
            AppendAttribute(builder, "skipped", result.SkipCount.ToString());
            AppendAttribute(builder, "inconclusive", result.InconclusiveCount.ToString());
            AppendAttribute(builder, "duration", result.Duration.ToString("0.###"));
            builder.AppendLine(">");
            WriteResultNode(builder, result, 1);
            builder.AppendLine("</test-run>");
            File.WriteAllText(resultPath, builder.ToString(), Encoding.UTF8);
        }

        private static void WriteResultJson(ITestResultAdaptor result, string resultPath, string assemblyName)
        {
            string jsonPath = AIEditorTestRunPaths.ChangeExtension(resultPath, "json");
            TestRunResult report = new TestRunResult
            {
                requestId = "editmode-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"),
                projectName = "UnityAIGameKit",
                suite = assemblyName,
                target = result.FullName,
                executionMode = TestRunExecutionMode.BatchMode,
                status = result.FailCount > 0 ? TestRunStatus.Failed : TestRunStatus.Passed,
                message = result.ResultState,
                summary = new TestRunSummary
                {
                    total = GetTotal(result),
                    passed = result.PassCount,
                    failed = result.FailCount,
                    skipped = result.SkipCount,
                    inconclusive = result.InconclusiveCount,
                    durationSeconds = result.Duration
                },
                artifacts = new[]
                {
                    AIEditorTestRunPaths.Artifact("editmode-xml", TestRunArtifactKind.Xml, resultPath, "Unity Test Runner XML output.")
                },
                finishedAtUtc = DateTime.UtcNow.ToString("o")
            };

            AIEditorTestRunJson.WriteResult(jsonPath, report);
        }

        private static void WriteResultNode(StringBuilder builder, ITestResultAdaptor result, int indent)
        {
            string elementName = result.HasChildren ? "test-suite" : "test-case";
            AppendIndent(builder, indent);
            builder.Append('<').Append(elementName);
            AppendAttribute(builder, "name", result.Name);
            AppendAttribute(builder, "fullname", result.FullName);
            AppendAttribute(builder, "result", result.ResultState);
            AppendAttribute(builder, "duration", result.Duration.ToString("0.###"));
            builder.AppendLine(">");

            if (!string.IsNullOrWhiteSpace(result.Message) || !string.IsNullOrWhiteSpace(result.StackTrace))
            {
                AppendIndent(builder, indent + 1);
                builder.AppendLine("<failure>");
                AppendTextElement(builder, "message", result.Message, indent + 2);
                AppendTextElement(builder, "stack-trace", result.StackTrace, indent + 2);
                AppendIndent(builder, indent + 1);
                builder.AppendLine("</failure>");
            }

            if (result.HasChildren)
            {
                foreach (ITestResultAdaptor child in result.Children)
                {
                    WriteResultNode(builder, child, indent + 1);
                }
            }

            AppendIndent(builder, indent);
            builder.Append("</").Append(elementName).AppendLine(">");
        }

        private static void AppendTextElement(StringBuilder builder, string name, string value, int indent)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            AppendIndent(builder, indent);
            builder.Append('<').Append(name).Append('>');
            builder.Append(SecurityElement.Escape(value));
            builder.Append("</").Append(name).AppendLine(">");
        }

        private static void AppendAttribute(StringBuilder builder, string name, string value)
        {
            builder.Append(' ').Append(name).Append("=\"").Append(SecurityElement.Escape(value ?? string.Empty)).Append('\"');
        }

        private static void AppendIndent(StringBuilder builder, int indent)
        {
            builder.Append(' ', indent * 2);
        }

        private static int GetTotal(ITestResultAdaptor result)
        {
            return result.PassCount + result.FailCount + result.SkipCount + result.InconclusiveCount;
        }

        private static void ExitIfBatchMode(int exitCode)
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private sealed class ResultCallbacks : ICallbacks
        {
            private readonly BatchStatusHeartbeat m_status;

            public ResultCallbacks(BatchStatusHeartbeat status)
            {
                m_status = status;
            }

            public ITestResultAdaptor Result { get; private set; }

            public void RunStarted(ITestAdaptor testsToRun)
            {
                m_status.SetPhase("TestRunning", "Unity Test Runner started.");
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                Result = result;
                m_status.SetPhase("TestFinished", "Unity Test Runner finished.");
            }

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result) { }
        }

        private sealed class BatchStatusHeartbeat : IDisposable
        {
            private const int HeartbeatIntervalMs = 1000;

            private readonly object m_lock = new object();
            private readonly object m_writeLock = new object();
            private readonly string m_path;
            private readonly Thread m_thread;
            private volatile bool m_isRunning;
            private string m_phase = "Created";
            private string m_message = string.Empty;
            private string m_mainThreadHeartbeatUtc = string.Empty;
            private long m_mainThreadHeartbeatUnixMs;

            private BatchStatusHeartbeat(string path)
            {
                m_path = path;
                if (string.IsNullOrWhiteSpace(m_path))
                {
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(m_path));
                TouchMainThreadHeartbeat();
                EditorApplication.update += OnEditorUpdate;
                m_isRunning = true;
                m_thread = new Thread(HeartbeatLoop)
                {
                    IsBackground = true,
                    Name = "AI TestRun batch heartbeat"
                };
                m_thread.Start();
            }

            public static BatchStatusHeartbeat FromCommandLine()
            {
                string path = GetCommandLineArg(StatusPathArg);
                return new BatchStatusHeartbeat(string.IsNullOrWhiteSpace(path) ? string.Empty : Path.GetFullPath(path));
            }

            public void SetPhase(string phase, string message)
            {
                lock (m_lock)
                {
                    m_phase = phase;
                    m_message = message;
                }

                Write();
            }

            public void Stop()
            {
                if (string.IsNullOrWhiteSpace(m_path))
                {
                    return;
                }

                m_isRunning = false;
                EditorApplication.update -= OnEditorUpdate;
                Write();
                m_thread?.Join(HeartbeatIntervalMs * 2);
            }

            public void Dispose()
            {
                Stop();
            }

            private void HeartbeatLoop()
            {
                while (m_isRunning)
                {
                    Write();
                    Thread.Sleep(HeartbeatIntervalMs);
                }
            }

            private void OnEditorUpdate()
            {
                TouchMainThreadHeartbeat();
            }

            private void TouchMainThreadHeartbeat()
            {
                DateTime utcNow = DateTime.UtcNow;
                lock (m_lock)
                {
                    m_mainThreadHeartbeatUtc = utcNow.ToString("o");
                    m_mainThreadHeartbeatUnixMs = new DateTimeOffset(utcNow).ToUnixTimeMilliseconds();
                }
            }

            private void Write()
            {
                if (string.IsNullOrWhiteSpace(m_path))
                {
                    return;
                }

                string phase;
                string message;
                string mainThreadHeartbeatUtc;
                long mainThreadHeartbeatUnixMs;
                lock (m_lock)
                {
                    phase = m_phase;
                    message = m_message;
                    mainThreadHeartbeatUtc = m_mainThreadHeartbeatUtc;
                    mainThreadHeartbeatUnixMs = m_mainThreadHeartbeatUnixMs;
                }

                string json = "{"
                    + "\"phase\":\"" + EscapeJson(phase) + "\","
                    + "\"message\":\"" + EscapeJson(message) + "\","
                    + "\"heartbeatUtc\":\"" + EscapeJson(DateTime.UtcNow.ToString("o")) + "\","
                    + "\"heartbeatUnixMs\":" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + ","
                    + "\"mainThreadHeartbeatUtc\":\"" + EscapeJson(mainThreadHeartbeatUtc) + "\","
                    + "\"mainThreadHeartbeatUnixMs\":" + mainThreadHeartbeatUnixMs
                    + "}";

                lock (m_writeLock)
                {
                    string tempPath = m_path + ".tmp";
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }

                    File.WriteAllText(tempPath, json, Encoding.UTF8);
                    if (File.Exists(m_path))
                    {
                        File.Delete(m_path);
                    }

                    File.Move(tempPath, m_path);
                }
            }

            private static string EscapeJson(string value)
            {
                return (value ?? string.Empty)
                    .Replace("\\", "\\\\")
                    .Replace("\"", "\\\"")
                    .Replace("\r", "\\r")
                    .Replace("\n", "\\n");
            }
        }
    }
}
