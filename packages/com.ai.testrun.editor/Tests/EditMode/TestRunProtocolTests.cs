using System;
using System.IO;
using AI.TestRun.Core;
using AI.TestRun.Editor;
using NUnit.Framework;

namespace AI.TestRun.Tests
{
    public sealed class TestRunProtocolTests
    {
        [Test]
        public void RequestDefaultsUseCurrentJsonProtocol()
        {
            TestRunRequest request = new TestRunRequest
            {
                requestId = "request-001",
                projectName = "UnityAIGameKit",
                executionMode = TestRunExecutionMode.BatchMode,
                suite = "AI.TestRun.Tests"
            };

            Assert.AreEqual("ai.testrun.request", request.schema);
            Assert.AreEqual(TestRunProtocol.CurrentVersion, request.protocolVersion);
            Assert.AreEqual(TestRunExecutionMode.BatchMode, request.executionMode);
            Assert.AreEqual("AI.TestRun.Tests", request.suite);
        }

        [Test]
        public void ArtifactHelperBuildsStableReference()
        {
            TestRunArtifactRef artifact = AIEditorTestRunPaths.Artifact(
                "result-json",
                TestRunArtifactKind.Json,
                "Generated/TestRunEditModeResults.json",
                "TestRun JSON result.");

            Assert.AreEqual("result-json", artifact.id);
            Assert.AreEqual(TestRunArtifactKind.Json, artifact.kind);
            Assert.AreEqual("Generated/TestRunEditModeResults.json", artifact.path);
            Assert.AreEqual("TestRun JSON result.", artifact.description);
        }

        [Test]
        public void ArtifactHelperCanAttachMetadata()
        {
            TestRunArtifactRef artifact = AIEditorTestRunPaths.Artifact(
                "video-artifact",
                TestRunArtifactKind.Video,
                "Generated/Reports/TestRun/video.mp4",
                "Video artifact.",
                "{\"fps\":30}");

            Assert.AreEqual("{\"fps\":30}", artifact.metadataJson);
        }

        [Test]
        public void EditorJsonWritesResultFile()
        {
            string path = Path.Combine(Path.GetTempPath(), "ai-testrun-" + Guid.NewGuid().ToString("N"), "result.json");
            TestRunResult result = new TestRunResult
            {
                requestId = "request-002",
                projectName = "UnityAIGameKit",
                suite = "AI.TestRun.Tests",
                executionMode = TestRunExecutionMode.BatchMode,
                status = TestRunStatus.Passed,
                summary = new TestRunSummary
                {
                    total = 1,
                    passed = 1,
                    failed = 0
                }
            };

            AIEditorTestRunJson.WriteResult(path, result);

            Assert.IsTrue(File.Exists(path));
            string text = File.ReadAllText(path);
            StringAssert.Contains("ai.testrun.result", text);
            StringAssert.Contains("request-002", text);
        }

        [Test]
        public void RequestExecutorRunsDataDrivenSteps()
        {
            TestRunRequest request = new TestRunRequest
            {
                requestId = "request-003",
                projectName = "UnityAIGameKit",
                executionMode = TestRunExecutionMode.BatchMode,
                suite = "AI.TestRun.Tests",
                steps = new[]
                {
                    new TestRunStepRequest
                    {
                        stepId = "protocol-valid",
                        command = "testrun.assertProtocol"
                    },
                    new TestRunStepRequest
                    {
                        stepId = "ping",
                        command = "testrun.ping"
                    }
                }
            };

            TestRunResult result = AIEditorTestRunRequestExecutor.Execute(request);

            Assert.AreEqual(TestRunStatus.Passed, result.status);
            Assert.AreEqual(2, result.summary.total);
            Assert.AreEqual(2, result.summary.passed);
            Assert.AreEqual(0, result.summary.failed);
        }

        [Test]
        public void CaptureVideoOneShotIsRejectedBySynchronousExecutor()
        {
            TestRunRequest request = new TestRunRequest
            {
                requestId = "request-004",
                projectName = "UnityAIGameKit",
                executionMode = TestRunExecutionMode.BatchMode,
                suite = "AI.TestRun.Tests",
                steps = new[]
                {
                    new TestRunStepRequest
                    {
                        stepId = "video",
                        command = "capture.video",
                        argsJson = "{\"action\":\"oneShot\",\"outputKind\":\"mp4\",\"artifactName\":\"smoke-video\"}"
                    }
                }
            };

            TestRunResult result = AIEditorTestRunRequestExecutor.Execute(request);

            Assert.AreEqual(TestRunStatus.Failed, result.status);
            Assert.AreEqual(1, result.summary.total);
            Assert.AreEqual(1, result.summary.failed);
            Assert.AreEqual(TestRunStatus.Failed, result.steps[0].status);
            Assert.AreEqual(1, result.steps[0].artifacts.Length);
            Assert.AreEqual(TestRunArtifactKind.Video, result.steps[0].artifacts[0].kind);
            StringAssert.Contains("batch request runner", result.steps[0].message);
            StringAssert.Contains("outputKind", result.steps[0].artifacts[0].metadataJson);
        }

        [Test]
        public void LiveVideoBeginRejectsUnsupportedExecutionContext()
        {
            TestRunRequest request = new TestRunRequest
            {
                requestId = "request-005",
                projectName = "UnityAIGameKit",
                executionMode = TestRunExecutionMode.LiveEditor,
                suite = "AI.TestRun.Tests",
                steps = new[]
                {
                    new TestRunStepRequest
                    {
                        stepId = "video-begin",
                        command = "capture.video",
                        argsJson = "{\"action\":\"begin\",\"outputKind\":\"mp4\",\"artifactName\":\"live-video\"}"
                    }
                }
            };

            TestRunResult result = AIEditorTestRunRequestExecutor.Execute(request);

            Assert.AreEqual(TestRunStatus.Failed, result.status);
            Assert.AreEqual(TestRunStatus.Failed, result.steps[0].status);
            Assert.That(result.steps[0].message, Does.Contain("batchmode").Or.Contain("PlayMode"));
        }
    }
}
