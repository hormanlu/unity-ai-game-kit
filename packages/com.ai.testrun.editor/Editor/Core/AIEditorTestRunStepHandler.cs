using System;
using System.Collections.Generic;
using System.Diagnostics;
using AI.TestRun.Core;

namespace AI.TestRun.Editor
{
    public interface IAIEditorTestRunStepHandler
    {
        string Command { get; }

        TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context);
    }

    public static class AIEditorTestRunStepResultFactory
    {
        public static TestRunStepResult RunTimed(TestRunStepRequest step, Func<TestRunStepResult> action)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            try
            {
                TestRunStepResult result = action();
                result.durationSeconds = stopwatch.Elapsed.TotalSeconds;
                return result;
            }
            catch (Exception ex)
            {
                return Complete(step, TestRunStatus.Error, ex.Message, stopwatch, null);
            }
        }

        public static TestRunStepResult Complete(
            TestRunStepRequest step,
            TestRunStatus status,
            string message,
            Stopwatch stopwatch = null,
            TestRunArtifactRef[] artifacts = null)
        {
            stopwatch?.Stop();
            return new TestRunStepResult
            {
                stepId = step?.stepId,
                command = step?.command,
                status = status,
                message = message,
                durationSeconds = stopwatch != null ? stopwatch.Elapsed.TotalSeconds : 0,
                artifacts = artifacts ?? Array.Empty<TestRunArtifactRef>()
            };
        }
    }

    public static class AIEditorTestRunStepRegistry
    {
        private static readonly List<IAIEditorTestRunStepHandler> s_handlers = new List<IAIEditorTestRunStepHandler>
        {
            new TestRunPingStepHandler(),
            new TestRunAssertProtocolStepHandler(),
            new EditorAssertPathExistsStepHandler(),
            new EditorAssertSceneExistsStepHandler(),
            new EditorOpenSceneStepHandler(),
            new EditorEnterPlayModeStepHandler(),
            new EditorExitPlayModeStepHandler(),
            new EditorProcessInboxStepHandler(),
            new EditorInvokeStaticStepHandler(),
            new CaptureScreenshotStepHandler(),
            new CaptureVideoStepHandler()
        };

        public static void Register(IAIEditorTestRunStepHandler handler)
        {
            if (handler == null || string.IsNullOrWhiteSpace(handler.Command))
            {
                return;
            }

            for (int i = 0; i < s_handlers.Count; i++)
            {
                if (string.Equals(s_handlers[i].Command, handler.Command, StringComparison.Ordinal))
                {
                    s_handlers[i] = handler;
                    return;
                }
            }

            s_handlers.Add(handler);
        }

        public static bool TryGet(string command, out IAIEditorTestRunStepHandler handler)
        {
            for (int i = 0; i < s_handlers.Count; i++)
            {
                if (string.Equals(s_handlers[i].Command, command, StringComparison.Ordinal))
                {
                    handler = s_handlers[i];
                    return true;
                }
            }

            handler = null;
            return false;
        }
    }
}
