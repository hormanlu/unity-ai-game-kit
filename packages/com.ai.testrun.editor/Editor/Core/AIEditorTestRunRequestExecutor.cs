using System;
using System.IO;
using System.Security;
using System.Text;
using AI.TestRun.Core;

namespace AI.TestRun.Editor
{
    public static class AIEditorTestRunRequestExecutor
    {
        public static TestRunResult Execute(TestRunRequest request)
        {
            DateTime startedAtUtc = DateTime.UtcNow;
            TestRunStepRequest[] steps = request.steps ?? Array.Empty<TestRunStepRequest>();
            TestRunStepResult[] stepResults = new TestRunStepResult[steps.Length];
            int passed = 0;
            int failed = 0;
            int skipped = 0;

            for (int i = 0; i < steps.Length; i++)
            {
                TestRunStepResult stepResult = ExecuteStep(request, steps[i], null);
                stepResults[i] = stepResult;
                switch (stepResult.status)
                {
                    case TestRunStatus.Passed:
                        passed++;
                        break;
                    case TestRunStatus.Skipped:
                        skipped++;
                        break;
                    default:
                        failed++;
                        break;
                }
            }

            TestRunStatus status = failed > 0 ? TestRunStatus.Failed : TestRunStatus.Passed;
            DateTime finishedAtUtc = DateTime.UtcNow;
            return new TestRunResult
            {
                requestId = string.IsNullOrWhiteSpace(request.requestId) ? "request-" + startedAtUtc.ToString("yyyyMMddHHmmss") : request.requestId,
                projectName = request.projectName,
                suite = request.suite,
                target = request.target,
                executionMode = request.executionMode,
                status = status,
                message = status == TestRunStatus.Passed ? "Passed" : "One or more data-driven steps failed.",
                summary = new TestRunSummary
                {
                    total = steps.Length,
                    passed = passed,
                    failed = failed,
                    skipped = skipped,
                    inconclusive = 0,
                    durationSeconds = (finishedAtUtc - startedAtUtc).TotalSeconds
                },
                steps = stepResults,
                startedAtUtc = startedAtUtc.ToString("o"),
                finishedAtUtc = finishedAtUtc.ToString("o")
            };
        }

        public static TestRunResult Execute(TestRunRequest request, AIEditorTestRunContext context)
        {
            DateTime startedAtUtc = DateTime.UtcNow;
            TestRunStepRequest[] steps = request.steps ?? Array.Empty<TestRunStepRequest>();
            TestRunStepResult[] stepResults = new TestRunStepResult[steps.Length];
            int passed = 0;
            int failed = 0;
            int skipped = 0;

            for (int i = 0; i < steps.Length; i++)
            {
                TestRunStepResult stepResult = ExecuteStep(request, steps[i], context);
                stepResults[i] = stepResult;
                switch (stepResult.status)
                {
                    case TestRunStatus.Passed:
                        passed++;
                        break;
                    case TestRunStatus.Skipped:
                        skipped++;
                        break;
                    default:
                        failed++;
                        break;
                }
            }

            TestRunStatus status = failed > 0 ? TestRunStatus.Failed : TestRunStatus.Passed;
            DateTime finishedAtUtc = DateTime.UtcNow;
            return new TestRunResult
            {
                requestId = string.IsNullOrWhiteSpace(request.requestId) ? "request-" + startedAtUtc.ToString("yyyyMMddHHmmss") : request.requestId,
                projectName = request.projectName,
                suite = request.suite,
                target = request.target,
                executionMode = request.executionMode,
                status = status,
                message = status == TestRunStatus.Passed ? "Passed" : "One or more data-driven steps failed.",
                summary = new TestRunSummary
                {
                    total = steps.Length,
                    passed = passed,
                    failed = failed,
                    skipped = skipped,
                    inconclusive = 0,
                    durationSeconds = (finishedAtUtc - startedAtUtc).TotalSeconds
                },
                steps = stepResults,
                startedAtUtc = startedAtUtc.ToString("o"),
                finishedAtUtc = finishedAtUtc.ToString("o")
            };
        }

        public static void WriteResultFiles(string xmlPath, TestRunResult result)
        {
            string directory = Path.GetDirectoryName(xmlPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(xmlPath, BuildResultXml(result), Encoding.UTF8);
            AIEditorTestRunJson.WriteResult(AIEditorTestRunPaths.ChangeExtension(xmlPath, "json"), result);
            File.WriteAllText(Path.Combine(directory ?? string.Empty, "summary.json"), BuildSummaryJson(xmlPath, result), Encoding.UTF8);
        }

        public static TestRunStepResult ExecuteSingleStep(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            return ExecuteStep(request, step, context);
        }

        private static TestRunStepResult ExecuteStep(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            if (step == null)
            {
                return AIEditorTestRunStepResultFactory.Complete(null, TestRunStatus.Failed, "Step is null.");
            }

            if (!AIEditorTestRunStepRegistry.TryGet(step.command, out IAIEditorTestRunStepHandler handler))
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, $"Unknown TestRun command: {step.command}");
            }

            return AIEditorTestRunStepResultFactory.RunTimed(step, () =>
            {
                return handler.Execute(request, step, context ?? new AIEditorTestRunContext(Path.Combine("Generated", "TestRunEditModeResults.xml")));
            });
        }

        private static string BuildResultXml(TestRunResult result)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            builder.Append("<test-run");
            AppendAttribute(builder, "name", result.suite);
            AppendAttribute(builder, "fullname", result.target);
            AppendAttribute(builder, "result", result.status.ToString());
            AppendAttribute(builder, "total", (result.summary?.total ?? 0).ToString());
            AppendAttribute(builder, "passed", (result.summary?.passed ?? 0).ToString());
            AppendAttribute(builder, "failed", (result.summary?.failed ?? 0).ToString());
            AppendAttribute(builder, "skipped", (result.summary?.skipped ?? 0).ToString());
            AppendAttribute(builder, "inconclusive", (result.summary?.inconclusive ?? 0).ToString());
            AppendAttribute(builder, "duration", (result.summary?.durationSeconds ?? 0).ToString("0.###"));
            builder.AppendLine(">");

            TestRunStepResult[] steps = result.steps ?? Array.Empty<TestRunStepResult>();
            foreach (TestRunStepResult step in steps)
            {
                builder.Append("  <test-case");
                AppendAttribute(builder, "name", step.stepId);
                AppendAttribute(builder, "fullname", step.command);
                AppendAttribute(builder, "result", step.status.ToString());
                AppendAttribute(builder, "duration", step.durationSeconds.ToString("0.###"));
                builder.AppendLine(">");
                if (step.status != TestRunStatus.Passed)
                {
                    builder.AppendLine("    <failure>");
                    builder.Append("      <message>");
                    builder.Append(SecurityElement.Escape(step.message ?? string.Empty));
                    builder.AppendLine("</message>");
                    builder.AppendLine("    </failure>");
                }

                builder.AppendLine("  </test-case>");
            }

            builder.AppendLine("</test-run>");
            return builder.ToString();
        }

        private static string BuildSummaryJson(string xmlPath, TestRunResult result)
        {
            TestRunSummary summary = result.summary ?? new TestRunSummary();
            string jsonPath = AIEditorTestRunPaths.ChangeExtension(xmlPath, "json");
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("{");
            AppendJsonField(builder, "schema", "ai.testrun.summary", trailingComma: true);
            AppendJsonField(builder, "requestId", result.requestId, trailingComma: true);
            AppendJsonField(builder, "suite", result.suite, trailingComma: true);
            AppendJsonField(builder, "target", result.target, trailingComma: true);
            AppendJsonField(builder, "status", result.status.ToString(), trailingComma: true);
            AppendJsonField(builder, "message", result.message, trailingComma: true);
            AppendJsonNumber(builder, "total", summary.total, trailingComma: true);
            AppendJsonNumber(builder, "passed", summary.passed, trailingComma: true);
            AppendJsonNumber(builder, "failed", summary.failed, trailingComma: true);
            AppendJsonNumber(builder, "skipped", summary.skipped, trailingComma: true);
            AppendJsonNumber(builder, "inconclusive", summary.inconclusive, trailingComma: true);
            AppendJsonNumber(builder, "durationSeconds", summary.durationSeconds, trailingComma: true);
            AppendJsonField(builder, "resultXml", xmlPath, trailingComma: true);
            AppendJsonField(builder, "resultJson", jsonPath, trailingComma: false);
            builder.AppendLine("}");
            return builder.ToString();
        }

        private static void AppendJsonField(StringBuilder builder, string name, string value, bool trailingComma)
        {
            builder.Append("  \"");
            builder.Append(EscapeJson(name));
            builder.Append("\": \"");
            builder.Append(EscapeJson(value ?? string.Empty));
            builder.Append(trailingComma ? "\"," : "\"");
            builder.AppendLine();
        }

        private static void AppendJsonNumber(StringBuilder builder, string name, int value, bool trailingComma)
        {
            builder.Append("  \"");
            builder.Append(EscapeJson(name));
            builder.Append("\": ");
            builder.Append(value);
            if (trailingComma)
            {
                builder.Append(',');
            }

            builder.AppendLine();
        }

        private static void AppendJsonNumber(StringBuilder builder, string name, double value, bool trailingComma)
        {
            builder.Append("  \"");
            builder.Append(EscapeJson(name));
            builder.Append("\": ");
            builder.Append(value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
            if (trailingComma)
            {
                builder.Append(',');
            }

            builder.AppendLine();
        }

        private static string EscapeJson(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n");
        }

        private static void AppendAttribute(StringBuilder builder, string name, string value)
        {
            builder.Append(' ').Append(name).Append("=\"").Append(SecurityElement.Escape(value ?? string.Empty)).Append('"');
        }
    }
}
