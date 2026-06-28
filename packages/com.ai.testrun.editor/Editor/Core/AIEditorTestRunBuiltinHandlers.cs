using System;
using System.IO;
using System.Reflection;
using AI.TestRun.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AI.TestRun.Editor
{
    internal sealed class TestRunPingStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "testrun.ping";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, "pong");
        }
    }

    internal sealed class TestRunAssertProtocolStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "testrun.assertProtocol";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            if (!string.Equals(request.schema, TestRunProtocol.DefaultSchema, StringComparison.Ordinal))
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, $"Invalid schema: {request.schema}");
            }

            if (!string.Equals(request.protocolVersion, TestRunProtocol.CurrentVersion, StringComparison.Ordinal))
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, $"Invalid protocolVersion: {request.protocolVersion}");
            }

            if (string.IsNullOrWhiteSpace(request.requestId))
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, "requestId is required.");
            }

            return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, "Protocol fields are valid.");
        }
    }

    internal sealed class EditorAssertPathExistsStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "editor.assertPathExists";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            string path = context.ResolveFileSystemPath(step.target);
            bool exists = File.Exists(path) || Directory.Exists(path);
            return AIEditorTestRunStepResultFactory.Complete(
                step,
                exists ? TestRunStatus.Passed : TestRunStatus.Failed,
                exists ? $"Path exists: {path}" : $"Path does not exist: {path}");
        }
    }

    internal sealed class EditorAssertSceneExistsStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "editor.assertSceneExists";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            if (string.IsNullOrWhiteSpace(step.target))
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, "Scene asset path is required.");
            }

            SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(step.target);
            return AIEditorTestRunStepResultFactory.Complete(
                step,
                scene != null ? TestRunStatus.Passed : TestRunStatus.Failed,
                scene != null ? $"Scene exists: {step.target}" : $"Scene does not exist: {step.target}");
        }
    }

    internal sealed class EditorOpenSceneStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "editor.openScene";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            if (string.IsNullOrWhiteSpace(step.target))
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, "Scene asset path is required.");
            }

            SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(step.target);
            if (scene == null)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, $"Scene does not exist: {step.target}");
            }

            EditorSceneManager.OpenScene(step.target);
            return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, $"Opened scene: {step.target}");
        }
    }

    internal sealed class EditorEnterPlayModeStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "editor.enterPlayMode";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            if (EditorApplication.isPlaying)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, "Editor is already in PlayMode.");
            }

            EditorApplication.isPlaying = true;
            return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, "PlayMode enter requested.");
        }
    }

    internal sealed class EditorExitPlayModeStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "editor.exitPlayMode";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            if (!EditorApplication.isPlaying)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, "Editor is already outside PlayMode.");
            }

            EditorApplication.isPlaying = false;
            return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, "PlayMode exit requested.");
        }
    }

    internal sealed class EditorProcessInboxStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "editor.processInbox";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            string driverTypeName = Environment.GetEnvironmentVariable("AI_TESTRUN_EDITOR_INBOX_DRIVER_TYPE");
            if (string.IsNullOrWhiteSpace(driverTypeName))
            {
                driverTypeName = "Game.Runtime.Editor.Protocol.AIEditorNetInboxDriver, Assembly-CSharp-Editor";
            }

            Type driverType = Type.GetType(driverTypeName);
            MethodInfo method = driverType?.GetMethod("ProcessInbox", BindingFlags.Public | BindingFlags.Static);
            if (method == null)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Skipped, "Editor inbox driver is not available in this project.");
            }

            object value = method.Invoke(null, null);
            int count = value is int processedCount ? processedCount : 0;
            return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, $"Processed editor inbox requests: {count}");
        }
    }

    internal sealed class EditorInvokeStaticStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "editor.invokeStatic";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            string[] targetParts = (step.target ?? string.Empty).Split(new[] { "::" }, StringSplitOptions.None);
            if (targetParts.Length != 2 || string.IsNullOrWhiteSpace(targetParts[0]) || string.IsNullOrWhiteSpace(targetParts[1]))
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, "target must be 'TypeName::MethodName'.");
            }

            Type type = ResolveType(targetParts[0]);
            if (type == null)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, $"Type not found: {targetParts[0]}");
            }

            MethodInfo method = type.GetMethod(targetParts[1], BindingFlags.Public | BindingFlags.Static);
            if (method == null)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, $"Public static method not found: {step.target}");
            }

            try
            {
                object result = Invoke(method, step.argsJson);
                return InterpretResult(step, result);
            }
            catch (TargetInvocationException exception) when (exception.InnerException != null)
            {
                Exception inner = exception.InnerException;
                return AIEditorTestRunStepResultFactory.Complete(
                    step,
                    TestRunStatus.Failed,
                    $"{inner.GetType().Name}: {inner.Message}\n{inner.StackTrace}");
            }
        }

        private static Type ResolveType(string typeName)
        {
            Type type = Type.GetType(typeName);
            if (type != null)
            {
                return type;
            }

            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                type = assemblies[i].GetType(typeName);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static object Invoke(MethodInfo method, string argsJson)
        {
            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length == 0)
            {
                return method.Invoke(null, null);
            }

            if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string))
            {
                return method.Invoke(null, new object[] { argsJson ?? string.Empty });
            }

            throw new InvalidOperationException("editor.invokeStatic supports methods with no parameters or one string parameter.");
        }

        private static TestRunStepResult InterpretResult(TestRunStepRequest step, object result)
        {
            if (result == null)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, "Static method completed.");
            }

            if (result is bool boolResult)
            {
                return AIEditorTestRunStepResultFactory.Complete(
                    step,
                    boolResult ? TestRunStatus.Passed : TestRunStatus.Failed,
                    boolResult ? "Static method returned true." : "Static method returned false.");
            }

            if (result is TestRunStepResult stepResult)
            {
                return stepResult;
            }

            return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Passed, result.ToString());
        }
    }

    internal sealed class CaptureScreenshotStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "capture.screenshot";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            string relativePath = string.IsNullOrWhiteSpace(step.target)
                ? Path.Combine("Generated", "TestRun", "Screenshots", $"{step.stepId}.png")
                : step.target;
            string path = context.ResolveFileSystemPath(relativePath);
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string captureMessage = AIEditorScreenshotCapture.CaptureOrWriteFallback(path);
            return AIEditorTestRunStepResultFactory.Complete(
                step,
                TestRunStatus.Passed,
                $"{captureMessage} Path: {path}",
                artifacts: new[]
                {
                    AIEditorTestRunPaths.Artifact(step.stepId + "-screenshot", TestRunArtifactKind.Screenshot, path, "Editor screenshot capture request.")
                });
        }
    }

    internal sealed class CaptureVideoStepHandler : IAIEditorTestRunStepHandler
    {
        public string Command => "capture.video";

        public TestRunStepResult Execute(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            return AIEditorRecordService.ExecuteCaptureVideo(request, step, context);
        }
    }
}
