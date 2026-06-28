using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using AI.TestRun.Core;
using UnityEditor;
using UnityEditor.Presets;
using UnityEngine;

namespace AI.TestRun.Editor
{
    [InitializeOnLoad]
    internal static class AIEditorRecordService
    {
        private const string SessionStateKey = "AI.TestRun.Editor.VideoBatchSession";
        private const string RecorderMissingMessage = "Unity Recorder package is not installed. Install com.unity.recorder before enabling capture.video execution.";
        private static readonly Type s_recorderControllerType = Type.GetType("UnityEditor.Recorder.RecorderController, Unity.Recorder.Editor");
        private static readonly Type s_recorderControllerSettingsType = Type.GetType("UnityEditor.Recorder.RecorderControllerSettings, Unity.Recorder.Editor");
        private static readonly Type s_movieRecorderSettingsType = Type.GetType("UnityEditor.Recorder.MovieRecorderSettings, Unity.Recorder.Editor");
        private static readonly Type s_gameViewInputSettingsType = Type.GetType("UnityEditor.Recorder.Input.GameViewInputSettings, Unity.Recorder.Editor");
        private static readonly Type s_cameraInputSettingsType = Type.GetType("UnityEditor.Recorder.Input.CameraInputSettings, Unity.Recorder.Editor");
        private static readonly Type s_renderTextureSamplerSettingsType = Type.GetType("UnityEditor.Recorder.Input.RenderTextureSamplerSettings, Unity.Recorder.Editor");

        private static VideoBatchSessionData s_session;
        private static object s_runtimeController;
        private static LiveVideoSessionData s_liveSession;
        private static object s_liveRuntimeController;
        private static double s_lastAsyncHeartbeatAt;

        static AIEditorRecordService()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
            RestoreSession();
        }

        public static bool IsRecorderPackageInstalled =>
            s_recorderControllerType != null &&
            s_recorderControllerSettingsType != null &&
            s_movieRecorderSettingsType != null &&
            s_gameViewInputSettingsType != null;

        public static TestRunVideoCaptureArgs ParseArgs(TestRunStepRequest step)
        {
            if (string.IsNullOrWhiteSpace(step?.argsJson))
            {
                return new TestRunVideoCaptureArgs();
            }

            try
            {
                TestRunVideoCaptureArgs args = JsonUtility.FromJson<TestRunVideoCaptureArgs>(step.argsJson);
                return args ?? new TestRunVideoCaptureArgs();
            }
            catch
            {
                return new TestRunVideoCaptureArgs();
            }
        }

        public static bool TryRunAsyncBatchRequest(TestRunRequest request, string resultPath)
        {
            if (request == null || !Application.isBatchMode)
            {
                return false;
            }

            int captureIndex = FindAsyncCaptureStepIndex(request);
            if (captureIndex < 0)
            {
                return false;
            }

            AIEditorTestRunContext context = new AIEditorTestRunContext(resultPath);
            TestRunStepRequest captureStep = request.steps[captureIndex];
            TestRunVideoCaptureArgs captureArgs = ParseArgs(captureStep);

            if (!string.Equals(NormalizeAction(captureArgs.action), "oneshot", StringComparison.Ordinal))
            {
                return false;
            }

            VideoBatchSessionData prepared = PrepareSessionData(request, captureIndex, context);
            if (prepared == null)
            {
                return false;
            }

            if (!IsRecorderPackageInstalled)
            {
                prepared.immediateFinalize = true;
                prepared.immediateMessage = RecorderMissingMessage;
            }

            if (prepared.immediateFinalize)
            {
                FinalizeImmediate(prepared);
                return true;
            }

            s_session = prepared;
            PersistSession();

            if (!EditorApplication.isPlaying)
            {
                EditorApplication.EnterPlaymode();
            }

            return true;
        }

        public static TestRunStepResult ExecuteCaptureVideo(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            TestRunVideoCaptureArgs args = ParseArgs(step);
            string action = NormalizeAction(args.action);
            TestRunArtifactRef artifact = CreateArtifact(request, step, context, args, durationOverrideSeconds: 0);

            if (!IsRecorderPackageInstalled)
            {
                return AIEditorTestRunStepResultFactory.Complete(
                    step,
                    TestRunStatus.Failed,
                    RecorderMissingMessage,
                    artifacts: new[] { artifact });
            }

            if (Application.isBatchMode && string.Equals(action, "oneshot", StringComparison.Ordinal))
            {
                return AIEditorTestRunStepResultFactory.Complete(
                    step,
                    TestRunStatus.Failed,
                    "capture.video oneShot is executed by the batch request runner, not the synchronous step executor.",
                    artifacts: new[] { artifact });
            }

            if (string.Equals(action, "begin", StringComparison.Ordinal))
            {
                return BeginLiveRecording(request, step, context, args);
            }

            if (string.Equals(action, "end", StringComparison.Ordinal))
            {
                return EndLiveRecording(request, step, context);
            }

            if (string.Equals(action, "probe", StringComparison.Ordinal))
            {
                return AIEditorTestRunStepResultFactory.Complete(
                    step,
                    TestRunStatus.Passed,
                    "capture.video probe recognized. Recorder-backed batch oneShot and live begin/end are available.",
                    artifacts: new[] { artifact });
            }

            return AIEditorTestRunStepResultFactory.Complete(
                step,
                TestRunStatus.Skipped,
                "capture.video currently supports batch oneShot and live-editor begin/end. The requested action is not executable in this context.",
                artifacts: new[] { artifact });
        }

        private static TestRunStepResult BeginLiveRecording(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context, TestRunVideoCaptureArgs args)
        {
            if (Application.isBatchMode)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, "capture.video begin is not supported in batchmode.");
            }

            if (!EditorApplication.isPlaying)
            {
                return AIEditorTestRunStepResultFactory.Complete(
                    step,
                    TestRunStatus.Failed,
                    "capture.video begin requires the editor to already be in PlayMode. Send a previous live request to enter PlayMode first.");
            }

            if (s_liveSession != null)
            {
                return AIEditorTestRunStepResultFactory.Complete(
                    step,
                    TestRunStatus.Failed,
                    $"A live video capture session is already active: {s_liveSession.outputPath}");
            }

            string presetError = ValidatePresetPath(args);
            if (!string.IsNullOrWhiteSpace(presetError))
            {
                return AIEditorTestRunStepResultFactory.Complete(
                    step,
                    TestRunStatus.Failed,
                    presetError,
                    artifacts: new[] { CreateArtifact(request, step, context, args, 0, failureReason: presetError) });
            }

            string outputPath = ResolveArtifactPath(context, step, args);
            string directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            try
            {
                object controllerSettings = CreateControllerSettings(args, manualRecordMode: true, durationSeconds: 0);
                object movieSettings = CreateMovieRecorderSettings(args, outputPath);
                Invoke(controllerSettings, "AddRecorderSettings", movieSettings);

                s_liveRuntimeController = Activator.CreateInstance(s_recorderControllerType, controllerSettings);
                Invoke(s_liveRuntimeController, "PrepareRecording");
                bool started = InvokeBool(s_liveRuntimeController, "StartRecording");
                if (!started)
                {
                    throw new InvalidOperationException("RecorderController.StartRecording returned false.");
                }

                s_liveSession = new LiveVideoSessionData
                {
                    outputPath = outputPath,
                    startedAtUtc = DateTime.UtcNow.ToString("o"),
                    captureArgs = args
                };

                return AIEditorTestRunStepResultFactory.Complete(
                    step,
                    TestRunStatus.Passed,
                    $"Live video capture started: {outputPath}",
                    artifacts: new[] { CreateArtifact(request, step, context, args, durationOverrideSeconds: 0, resolvedPathOverride: outputPath) });
            }
            catch (Exception ex)
            {
                ClearLiveSession();
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, "Failed to start live Recorder: " + ex.Message);
            }
        }

        private static TestRunStepResult EndLiveRecording(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context)
        {
            if (Application.isBatchMode)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, "capture.video end is not supported in batchmode.");
            }

            if (s_liveSession == null)
            {
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, "No live video capture session is active.");
            }

            try
            {
                if (s_liveRuntimeController == null)
                {
                    throw new InvalidOperationException("Live Recorder controller is unavailable. The recording session may have been interrupted.");
                }

                Invoke(s_liveRuntimeController, "StopRecording");
                double durationSeconds = Math.Max(
                    0,
                    (DateTimeOffset.UtcNow - DateTimeOffset.Parse(s_liveSession.startedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)).TotalSeconds);
                bool exists = File.Exists(s_liveSession.outputPath);
                TestRunStatus status = exists ? TestRunStatus.Passed : TestRunStatus.Failed;
                string message = exists
                    ? $"Live video capture completed: {s_liveSession.outputPath}"
                    : $"Live video capture stopped but output file was not found: {s_liveSession.outputPath}";
                TestRunArtifactRef artifact = CreateArtifact(
                    request,
                    step,
                    context,
                    s_liveSession.captureArgs ?? new TestRunVideoCaptureArgs(),
                    durationSeconds,
                    s_liveSession.outputPath,
                    status == TestRunStatus.Failed ? message : string.Empty);
                TestRunStepResult result = AIEditorTestRunStepResultFactory.Complete(
                    step,
                    status,
                    message,
                    artifacts: new[] { artifact });
                result.durationSeconds = durationSeconds;
                ClearLiveSession();
                return result;
            }
            catch (Exception ex)
            {
                ClearLiveSession();
                return AIEditorTestRunStepResultFactory.Complete(step, TestRunStatus.Failed, "Failed to stop live Recorder: " + ex.Message);
            }
        }

        private static VideoBatchSessionData PrepareSessionData(TestRunRequest request, int captureIndex, AIEditorTestRunContext context)
        {
            VideoBatchSessionData session = new VideoBatchSessionData
            {
                request = request,
                resultPath = context.ResultPath,
                captureStepIndex = captureIndex,
                phase = "await_playmode",
                startedAtUtc = DateTime.UtcNow.ToString("o"),
                stepResults = new TestRunStepResult[request.steps.Length]
            };

            for (int i = 0; i < request.steps.Length; i++)
            {
                if (i == captureIndex)
                {
                    continue;
                }

                if (i > captureIndex)
                {
                    session.stepResults[i] = AIEditorTestRunStepResultFactory.Complete(
                        request.steps[i],
                        TestRunStatus.Skipped,
                        "Post-video steps are not supported yet in async batch video capture requests.");
                    continue;
                }

                session.stepResults[i] = AIEditorTestRunRequestExecutor.ExecuteSingleStep(request, request.steps[i], context);
                if (session.stepResults[i].status != TestRunStatus.Passed)
                {
                    session.immediateFinalize = true;
                    session.immediateMessage = "One or more pre-video steps failed.";
                }
            }

            session.captureStep = request.steps[captureIndex];
            session.captureArgs = ParseArgs(session.captureStep);
            ClearStopSignal(session.captureArgs);
            session.outputPath = ResolveArtifactPath(context, session.captureStep, session.captureArgs);
            session.durationSeconds = GetDurationSeconds(session.captureArgs);
            session.timeoutAtUtc = DateTime.UtcNow.AddSeconds(GetTimeoutSeconds(session.captureStep, session.captureArgs)).ToString("o");

            string presetError = ValidatePresetPath(session.captureArgs);
            if (!string.IsNullOrWhiteSpace(presetError))
            {
                session.immediateFinalize = true;
                session.immediateMessage = presetError;
            }

            if (!string.Equals(session.captureArgs.outputKind ?? "mp4", "mp4", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(session.captureArgs.outputKind ?? string.Empty, "webm", StringComparison.OrdinalIgnoreCase))
            {
                session.immediateFinalize = true;
                session.immediateMessage = $"Unsupported outputKind for Recorder-backed batch capture: {session.captureArgs.outputKind}. Currently supported: mp4, webm.";
            }

            return session;
        }

        private static void FinalizeImmediate(VideoBatchSessionData session)
        {
            TestRunStepResult captureResult = AIEditorTestRunStepResultFactory.Complete(
                session.captureStep,
                TestRunStatus.Failed,
                session.immediateMessage ?? "Video capture request failed before recording started.",
                artifacts: new[] { CreateArtifact(session.request, session.captureStep, new AIEditorTestRunContext(session.resultPath), session.captureArgs, 0, failureReason: session.immediateMessage) });
            session.stepResults[session.captureStepIndex] = captureResult;
            TestRunResult result = BuildFinalResult(session, "Failed");
            AIEditorTestRunRequestExecutor.WriteResultFiles(session.resultPath, result);
            ExitIfBatchMode(result.status == TestRunStatus.Passed ? 0 : 1);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (s_session == null)
            {
                RestoreSession();
            }

            if (s_session == null)
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode && string.Equals(s_session.phase, "await_playmode", StringComparison.Ordinal))
            {
                if (ShouldWaitForStartSignal())
                {
                    s_session.phase = "await_start_signal";
                    PersistSession();
                    return;
                }

                StartRecordingInPlayMode();
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode &&
                (string.Equals(s_session.phase, "recording_finished", StringComparison.Ordinal) ||
                 string.Equals(s_session.phase, "failed", StringComparison.Ordinal)))
            {
                FinalizeRecordedSession();
            }
        }

        private static void OnEditorUpdate()
        {
            if (s_session == null)
            {
                RestoreSession();
            }

            if (s_session == null)
            {
                return;
            }

            if (string.Equals(s_session.phase, "await_start_signal", StringComparison.Ordinal))
            {
                LogAsyncHeartbeat("Waiting for video start signal.");
                if (DateTime.UtcNow > DateTime.Parse(s_session.timeoutAtUtc))
                {
                    FailSession("Video capture timed out while waiting for start signal.");
                    return;
                }

                if (HasStartSignal())
                {
                    Debug.Log($"[AIEditorRecordService] Video start signal received: {s_session.captureArgs.startSignalKey}");
                    StartRecordingInPlayMode();
                }

                return;
            }

            if (!string.Equals(s_session.phase, "recording", StringComparison.Ordinal))
            {
                return;
            }

            LogAsyncHeartbeat("Video recording is active.");

            if (DateTime.UtcNow > DateTime.Parse(s_session.timeoutAtUtc))
            {
                FailSession("Video capture timed out.");
                return;
            }

            if (IsCameraFrameSequenceCaptureMode(s_session.captureArgs.captureMode))
            {
                CaptureCameraFrameSequenceDueFrames();
                if (ShouldStopAfterDuration())
                {
                    CompleteRecordingSession();
                }

                return;
            }

            if (s_runtimeController == null)
            {
                return;
            }

            CaptureDueFrames();
            if (ShouldStopAfterSignal())
            {
                CompleteRecordingSession();
                return;
            }

            if (ShouldStopAfterDuration())
            {
                CompleteRecordingSession();
                return;
            }

            if (!InvokeBool(s_runtimeController, "IsRecording"))
            {
                CompleteRecordingSession();
            }
        }

        private static void StartRecordingInPlayMode()
        {
            try
            {
                if (IsCameraFrameSequenceCaptureMode(s_session.captureArgs.captureMode))
                {
                    StartCameraFrameSequenceRecording();
                    return;
                }

                object controllerSettings = CreateControllerSettings(s_session.captureArgs, manualRecordMode: false, s_session.durationSeconds);
                object movieSettings = CreateMovieRecorderSettings(s_session.captureArgs, s_session.outputPath);
                Invoke(controllerSettings, "AddRecorderSettings", movieSettings);

                s_runtimeController = Activator.CreateInstance(s_recorderControllerType, controllerSettings);
                Invoke(s_runtimeController, "PrepareRecording");
                bool started = InvokeBool(s_runtimeController, "StartRecording");
                if (!started)
                {
                    throw new InvalidOperationException("RecorderController.StartRecording returned false.");
                }

                s_session.phase = "recording";
                s_session.recordingStartedAtUtc = DateTime.UtcNow.ToString("o");
                s_session.capturedFrameIndicesCsv = string.Empty;
                s_session.frameSequenceNextIndex = 0;
                PersistSession();
                Debug.Log($"[AIEditorRecordService] Video recording started: {s_session.outputPath}");
            }
            catch (Exception ex)
            {
                FailSession("Failed to start Recorder: " + ex.Message);
            }
        }

        private static void StartCameraFrameSequenceRecording()
        {
            PrepareFrameSequenceDirectory(s_session);
            s_session.phase = "recording";
            s_session.recordingStartedAtUtc = DateTime.UtcNow.ToString("o");
            s_session.capturedFrameIndicesCsv = string.Empty;
            s_session.frameSequenceNextIndex = 0;
            PersistSession();
            Debug.Log($"[AIEditorRecordService] Camera frame-sequence recording started: {s_session.outputPath}");
        }

        private static object CreateControllerSettings(TestRunVideoCaptureArgs args, bool manualRecordMode, float durationSeconds)
        {
            object controllerSettings = ScriptableObject.CreateInstance(s_recorderControllerSettingsType);
            SetProperty(controllerSettings, "FrameRate", (float)(args.targetFps > 0 ? args.targetFps : 30));
            SetProperty(controllerSettings, "CapFrameRate", true);
            SetProperty(controllerSettings, "ExitPlayMode", false);

            if (manualRecordMode)
            {
                Invoke(controllerSettings, "SetRecordModeToManual");
            }
            else
            {
                Invoke(controllerSettings, "SetRecordModeToTimeInterval", 0f, durationSeconds);
            }

            return controllerSettings;
        }

        private static object CreateMovieRecorderSettings(TestRunVideoCaptureArgs args, string outputPath)
        {
            object movieSettings = ScriptableObject.CreateInstance(s_movieRecorderSettingsType);
            ApplyPresetIfRequested(movieSettings, args);
            SetProperty(movieSettings, "OutputFile", GetRecorderOutputPath(outputPath));
            SetProperty(movieSettings, "CaptureAudio", args.captureAudio);
            TrySetMovieOutputFormat(movieSettings, args.outputKind);

            object imageInput = CreateImageInputSettings(args);

            SetProperty(movieSettings, "ImageInputSettings", imageInput);
            TrySetProperty(movieSettings, "CaptureAlpha", false);
            TrySetProperty(imageInput, "RecordTransparency", false);
            AssertImageInputSettings(movieSettings, args, imageInput);
            return movieSettings;
        }

        private static object CreateImageInputSettings(TestRunVideoCaptureArgs args)
        {
            bool useCameraInput = string.Equals(args.captureMode, "camera", StringComparison.OrdinalIgnoreCase);
            bool useCameraSamplerInput = IsCameraSamplerCaptureMode(args.captureMode);
            if (useCameraInput && s_cameraInputSettingsType == null)
            {
                throw new InvalidOperationException("capture.video camera mode requires Unity Recorder CameraInputSettings.");
            }

            if (useCameraSamplerInput && s_renderTextureSamplerSettingsType == null)
            {
                throw new InvalidOperationException("capture.video cameraSampler mode requires Unity Recorder RenderTextureSamplerSettings.");
            }

            Type inputType = useCameraSamplerInput
                ? s_renderTextureSamplerSettingsType
                : useCameraInput ? s_cameraInputSettingsType : s_gameViewInputSettingsType;
            object imageInput = Activator.CreateInstance(inputType);
            if (args.width > 0)
            {
                SetProperty(imageInput, "OutputWidth", Mathf.Max(64, args.width));
            }

            if (args.height > 0)
            {
                SetProperty(imageInput, "OutputHeight", Mathf.Max(64, args.height));
            }

            if (useCameraInput)
            {
                ConfigureCameraInput(imageInput, args);
            }
            else if (useCameraSamplerInput)
            {
                ConfigureCameraSamplerInput(imageInput, args);
            }

            return imageInput;
        }

        private static void ConfigureCameraInput(object imageInput, TestRunVideoCaptureArgs args)
        {
            TrySetEnumProperty(imageInput, "Source", "TaggedCamera");
            TrySetEnumProperty(imageInput, "Source", "MainCamera");
            TrySetEnumProperty(imageInput, "CameraSource", "TaggedCamera");
            TrySetEnumProperty(imageInput, "CameraSource", "MainCamera");
            TrySetProperty(imageInput, "CameraTag", string.IsNullOrWhiteSpace(args.source) ? "MainCamera" : args.source);
            TrySetProperty(imageInput, "Tag", string.IsNullOrWhiteSpace(args.source) ? "MainCamera" : args.source);
            // ScreenSpaceCamera HUD is rendered by MainCamera. Recorder's SRP CaptureUI path can fall back to GameView-like composition.
            TrySetProperty(imageInput, "CaptureUI", false);
        }

        private static void ConfigureCameraSamplerInput(object imageInput, TestRunVideoCaptureArgs args)
        {
            // RenderTextureSampler forces Recorder to sample a Unity-rendered camera texture instead of an Editor/GameView surface.
            // This avoids stale desktop/backbuffer pixels leaking into dark camera background areas in batch recordings.
            TrySetEnumProperty(imageInput, "Source", "MainCamera");
            TrySetEnumProperty(imageInput, "CameraSource", "MainCamera");
            TrySetProperty(imageInput, "CameraTag", string.IsNullOrWhiteSpace(args.source) ? "MainCamera" : args.source);
            int width = Mathf.Max(64, args.width > 0 ? args.width : 1920);
            int height = Mathf.Max(64, args.height > 0 ? args.height : 1080);
            TrySetProperty(imageInput, "RenderWidth", width);
            TrySetProperty(imageInput, "RenderHeight", height);
            TrySetProperty(imageInput, "OutputWidth", width);
            TrySetProperty(imageInput, "OutputHeight", height);
        }

        private static void AssertImageInputSettings(object movieSettings, TestRunVideoCaptureArgs args, object expectedInput)
        {
            bool useCameraInput = string.Equals(args.captureMode, "camera", StringComparison.OrdinalIgnoreCase);
            bool useCameraSamplerInput = IsCameraSamplerCaptureMode(args.captureMode);
            PropertyInfo property = movieSettings?.GetType().GetProperty("ImageInputSettings", BindingFlags.Public | BindingFlags.Instance);
            object actualInput = property != null && property.CanRead ? property.GetValue(movieSettings) : null;
            if (!ReferenceEquals(actualInput, expectedInput))
            {
                throw new InvalidOperationException($"Recorder ImageInputSettings did not bind the requested input. expected={expectedInput?.GetType().FullName}, actual={actualInput?.GetType().FullName}");
            }

            if (useCameraInput && actualInput?.GetType() != s_cameraInputSettingsType)
            {
                throw new InvalidOperationException($"capture.video camera mode must use CameraInputSettings, actual={actualInput?.GetType().FullName ?? "null"}.");
            }

            if (useCameraSamplerInput && actualInput?.GetType() != s_renderTextureSamplerSettingsType)
            {
                throw new InvalidOperationException($"capture.video cameraSampler mode must use RenderTextureSamplerSettings, actual={actualInput?.GetType().FullName ?? "null"}.");
            }
        }

        private static bool IsCameraSamplerCaptureMode(string captureMode)
        {
            return string.Equals(captureMode, "cameraSampler", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(captureMode, "renderTextureSampler", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsCameraFrameSequenceCaptureMode(string captureMode)
        {
            return string.Equals(captureMode, "cameraFrameSequence", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(captureMode, "cameraFrames", StringComparison.OrdinalIgnoreCase);
        }

        private static string ValidatePresetPath(TestRunVideoCaptureArgs args)
        {
            string presetPath = args?.presetPath;
            if (string.IsNullOrWhiteSpace(presetPath))
            {
                return string.Empty;
            }

            string assetPath = ResolvePresetAssetPath(presetPath);
            if (string.IsNullOrWhiteSpace(assetPath))
            {
                return $"Recorder preset was not found: {presetPath}";
            }

            if (AssetDatabase.LoadAssetAtPath<Preset>(assetPath) == null)
            {
                return $"Recorder preset is not a Unity Preset asset: {presetPath}";
            }

            return string.Empty;
        }

        private static void ApplyPresetIfRequested(object movieSettings, TestRunVideoCaptureArgs args)
        {
            string presetPath = args?.presetPath;
            if (string.IsNullOrWhiteSpace(presetPath))
            {
                return;
            }

            string assetPath = ResolvePresetAssetPath(presetPath);
            Preset preset = string.IsNullOrWhiteSpace(assetPath) ? null : AssetDatabase.LoadAssetAtPath<Preset>(assetPath);
            if (preset == null)
            {
                throw new FileNotFoundException($"Recorder preset was not found or is not a Unity Preset asset: {presetPath}", presetPath);
            }

            if (!preset.ApplyTo((UnityEngine.Object)movieSettings))
            {
                throw new InvalidOperationException($"Recorder preset could not be applied to MovieRecorderSettings: {presetPath}");
            }
        }

        private static string ResolvePresetAssetPath(string presetPath)
        {
            if (string.IsNullOrWhiteSpace(presetPath))
            {
                return string.Empty;
            }

            string normalizedPath = presetPath.Replace("\\", "/").Trim();
            if (normalizedPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ||
                normalizedPath.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
            {
                return AssetDatabase.LoadAssetAtPath<Preset>(normalizedPath) != null ? normalizedPath : string.Empty;
            }

            if (Path.IsPathRooted(normalizedPath))
            {
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace("\\", "/").TrimEnd('/');
                string fullPath = Path.GetFullPath(normalizedPath).Replace("\\", "/");
                if (!File.Exists(fullPath) || !fullPath.StartsWith(projectRoot + "/", StringComparison.OrdinalIgnoreCase))
                {
                    return string.Empty;
                }

                string relativePath = fullPath.Substring(projectRoot.Length + 1);
                return AssetDatabase.LoadAssetAtPath<Preset>(relativePath) != null ? relativePath : string.Empty;
            }

            string assetsPath = "Assets/" + normalizedPath.TrimStart('/');
            if (AssetDatabase.LoadAssetAtPath<Preset>(assetsPath) != null)
            {
                return assetsPath;
            }

            return AssetDatabase.LoadAssetAtPath<Preset>(normalizedPath) != null ? normalizedPath : string.Empty;
        }

        private static void CompleteRecordingSession()
        {
            double actualDurationSeconds = ResolveCurrentRecordingDurationSeconds();
            if (actualDurationSeconds > 0)
            {
                s_session.durationSeconds = (float)actualDurationSeconds;
            }

            s_session.phase = "recording_finished";
            PersistSession();
            Debug.Log($"[AIEditorRecordService] Video recording finishing: {s_session.outputPath}");

            try
            {
                if (IsCameraFrameSequenceCaptureMode(s_session.captureArgs.captureMode))
                {
                    EncodeCameraFrameSequence(s_session);
                }
                else if (s_runtimeController != null)
                {
                    Invoke(s_runtimeController, "StopRecording");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AIEditorRecordService] StopRecording raised an exception during finalize: " + ex.Message);
            }

            if (Application.isBatchMode)
            {
                FinalizeRecordedSession();
                return;
            }

            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void LogAsyncHeartbeat(string message)
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - s_lastAsyncHeartbeatAt < 5.0)
            {
                return;
            }

            s_lastAsyncHeartbeatAt = now;
            Debug.Log($"[AIEditorRecordService] {message} phase={s_session?.phase ?? string.Empty}");
        }

        private static void FinalizeRecordedSession()
        {
            try
            {
                AIEditorTestRunContext context = new AIEditorTestRunContext(s_session.resultPath);
                bool exists = File.Exists(s_session.outputPath);
                bool failed = string.Equals(s_session.phase, "failed", StringComparison.Ordinal);
                TestRunStatus status = failed
                    ? TestRunStatus.Failed
                    : (exists ? TestRunStatus.Passed : TestRunStatus.Failed);
                string message = failed
                    ? (s_session.immediateMessage ?? "Video capture failed.")
                    : (exists
                        ? $"Video capture completed: {s_session.outputPath}"
                        : $"Video capture finished but output file was not found: {s_session.outputPath}");

                TestRunArtifactRef artifact = CreateArtifact(
                    s_session.request,
                    s_session.captureStep,
                    context,
                    s_session.captureArgs,
                    s_session.durationSeconds,
                    failureReason: status == TestRunStatus.Failed ? message : string.Empty);
                if (status == TestRunStatus.Passed)
                {
                    ExtractCapturedFramesFromVideo(s_session);
                    string logAssertionFailure = ValidatePostRecordingLogAssertions(s_session);
                    if (!string.IsNullOrWhiteSpace(logAssertionFailure))
                    {
                        status = TestRunStatus.Failed;
                        message = logAssertionFailure;
                    }
                }

                List<TestRunArtifactRef> artifacts = new List<TestRunArtifactRef> { artifact };
                artifacts.AddRange(CreateFrameArtifacts(s_session));
                TestRunArtifactRef timelineArtifact = CreateTimelineArtifact(s_session, status == TestRunStatus.Passed ? string.Empty : message);
                if (timelineArtifact != null)
                {
                    artifacts.Add(timelineArtifact);
                }
                artifacts.AddRange(CreateBattleLogArtifacts(s_session));
                s_session.stepResults[s_session.captureStepIndex] = AIEditorTestRunStepResultFactory.Complete(
                    s_session.captureStep,
                    status,
                    message,
                    artifacts: artifacts.ToArray());
                s_session.stepResults[s_session.captureStepIndex].durationSeconds = s_session.durationSeconds;

                TestRunResult result = BuildFinalResult(s_session, status == TestRunStatus.Passed ? "Passed" : message);
                AIEditorTestRunRequestExecutor.WriteResultFiles(s_session.resultPath, result);
                ClearSession();
                ExitIfBatchMode(result.status == TestRunStatus.Passed ? 0 : 1);
            }
            catch (Exception ex)
            {
                ClearSession();
                Debug.LogException(ex);
                ExitIfBatchMode(1);
            }
        }

        private static void FailSession(string message)
        {
            try
            {
                if (s_runtimeController != null)
                {
                    Invoke(s_runtimeController, "StopRecording");
                }
            }
            catch
            {
            }

            s_session.phase = "failed";
            s_session.immediateMessage = message;
            PersistSession();

            if (Application.isBatchMode)
            {
                FinalizeRecordedSession();
                return;
            }

            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static bool ShouldStopAfterSignal()
        {
            if (s_session?.captureArgs == null ||
                string.IsNullOrWhiteSpace(s_session.captureArgs.stopSignalKey) ||
                !EditorPrefs.HasKey(s_session.captureArgs.stopSignalKey))
            {
                return false;
            }

            string value = EditorPrefs.GetString(s_session.captureArgs.stopSignalKey, string.Empty);
            DateTimeOffset signaledAt;
            if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out signaledAt))
            {
                signaledAt = DateTimeOffset.UtcNow;
            }

            float tailSeconds = Mathf.Max(0f, s_session.captureArgs.stopSignalTailSeconds);
            return (DateTimeOffset.UtcNow - signaledAt).TotalSeconds >= tailSeconds;
        }


        private static bool ShouldStopAfterDuration()
        {
            if (s_session == null || s_session.durationSeconds <= 0f)
            {
                return false;
            }

            return ResolveCurrentRecordingDurationSeconds() >= s_session.durationSeconds + 0.25f;
        }

        private static bool ShouldWaitForStartSignal()
        {
            return s_session?.captureArgs != null &&
                   !string.IsNullOrWhiteSpace(s_session.captureArgs.startSignalKey);
        }

        private static bool HasStartSignal()
        {
            return s_session?.captureArgs != null &&
                   !string.IsNullOrWhiteSpace(s_session.captureArgs.startSignalKey) &&
                   EditorPrefs.HasKey(s_session.captureArgs.startSignalKey);
        }

        private static void ClearStopSignal(TestRunVideoCaptureArgs args)
        {
            if (args == null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(args.startSignalKey))
            {
                EditorPrefs.DeleteKey(args.startSignalKey);
            }

            if (!string.IsNullOrWhiteSpace(args.stopSignalKey))
            {
                EditorPrefs.DeleteKey(args.stopSignalKey);
            }
        }

        private static double ResolveCurrentRecordingDurationSeconds()
        {
            if (s_session == null ||
                string.IsNullOrWhiteSpace(s_session.recordingStartedAtUtc) ||
                !DateTimeOffset.TryParse(s_session.recordingStartedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset startedAt))
            {
                return 0;
            }

            return Math.Max(0, (DateTimeOffset.UtcNow - startedAt).TotalSeconds);
        }

        private static TestRunResult BuildFinalResult(VideoBatchSessionData session, string defaultMessage)
        {
            int passed = 0;
            int failed = 0;
            int skipped = 0;
            TestRunStepResult[] results = session.stepResults ?? Array.Empty<TestRunStepResult>();
            for (int i = 0; i < results.Length; i++)
            {
                TestRunStepResult result = results[i];
                if (result == null)
                {
                    failed++;
                    continue;
                }

                switch (result.status)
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

            TestRunStatus finalStatus = failed > 0 ? TestRunStatus.Failed : TestRunStatus.Passed;
            DateTimeOffset startedAt = DateTimeOffset.Parse(session.startedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            DateTimeOffset finishedAt = DateTimeOffset.UtcNow;
            return new TestRunResult
            {
                requestId = session.request.requestId,
                projectName = session.request.projectName,
                suite = session.request.suite,
                target = session.request.target,
                executionMode = session.request.executionMode,
                status = finalStatus,
                message = finalStatus == TestRunStatus.Passed ? defaultMessage : (session.immediateMessage ?? defaultMessage ?? "One or more data-driven steps failed."),
                summary = new TestRunSummary
                {
                    total = results.Length,
                    passed = passed,
                    failed = failed,
                    skipped = skipped,
                    inconclusive = 0,
                    durationSeconds = Math.Max(0, (finishedAt - startedAt).TotalSeconds)
                },
                steps = results,
                startedAtUtc = startedAt.UtcDateTime.ToString("o"),
                finishedAtUtc = finishedAt.UtcDateTime.ToString("o")
            };
        }

        private static TestRunArtifactRef CreateArtifact(TestRunRequest request, TestRunStepRequest step, AIEditorTestRunContext context, TestRunVideoCaptureArgs args, double durationOverrideSeconds, string resolvedPathOverride = null, string failureReason = null)
        {
            string action = NormalizeAction(args.action);
            string outputKind = string.IsNullOrWhiteSpace(args.outputKind) ? "mp4" : args.outputKind;
            string resolvedPath = string.IsNullOrWhiteSpace(resolvedPathOverride)
                ? ResolveArtifactPath(context, step, args)
                : Path.GetFullPath(resolvedPathOverride);
            Vector2Int captureSize = ResolveCaptureSize(args);
            string directory = Path.GetDirectoryName(resolvedPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            TestRunVideoArtifactMetadata metadata = new TestRunVideoArtifactMetadata
            {
                profileId = args.profileId ?? string.Empty,
                outputKind = outputKind,
                width = captureSize.x,
                height = captureSize.y,
                fps = args.targetFps > 0 ? args.targetFps : 30,
                durationSec = durationOverrideSeconds > 0 ? durationOverrideSeconds : args.durationSeconds,
                triggerMode = request.executionMode == TestRunExecutionMode.LiveEditor ? "live-editor" : "batchmode",
                captureMode = string.IsNullOrWhiteSpace(args.captureMode) ? "gameView" : args.captureMode,
                source = args.source ?? string.Empty,
                action = action,
                presetPath = args.presetPath ?? string.Empty,
                recorderPackageInstalled = IsRecorderPackageInstalled,
                outputFileExists = File.Exists(resolvedPath),
                failureReason = failureReason ?? string.Empty
            };

            return AIEditorTestRunPaths.Artifact(
                step.stepId + "-video",
                TestRunArtifactKind.Video,
                resolvedPath,
                BuildArtifactDescription(action, IsRecorderPackageInstalled),
                JsonUtility.ToJson(metadata, true));
        }

        private static void CaptureDueFrames()
        {
            if (s_session?.captureArgs == null || string.IsNullOrWhiteSpace(s_session.captureArgs.frameCaptureSeconds))
            {
                return;
            }

            if (!DateTimeOffset.TryParse(s_session.recordingStartedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset startedAt))
            {
                return;
            }

            float elapsed = (float)Math.Max(0, (DateTimeOffset.UtcNow - startedAt).TotalSeconds);
            float[] frameSeconds = ResolveFrameCaptureSeconds(s_session);
            if (frameSeconds.Length == 0)
            {
                return;
            }

            HashSet<int> captured = ParseIndexSet(s_session.capturedFrameIndicesCsv);
            bool changed = false;
            for (int i = 0; i < frameSeconds.Length; i++)
            {
                if (captured.Contains(i) || elapsed < frameSeconds[i])
                {
                    continue;
                }

                // Key frames must be sourced from the recorded movie. ScreenCapture can
                // read an unstable Editor surface in batch mode and produce polluted PNGs.
                captured.Add(i);
                changed = true;
            }

            if (changed)
            {
                s_session.capturedFrameIndicesCsv = FormatIndexSet(captured);
                PersistSession();
            }
        }

        private static void CaptureCameraFrameSequenceDueFrames()
        {
            if (s_session?.captureArgs == null ||
                string.IsNullOrWhiteSpace(s_session.recordingStartedAtUtc) ||
                !DateTimeOffset.TryParse(s_session.recordingStartedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset startedAt))
            {
                return;
            }

            float elapsed = (float)Math.Max(0, (DateTimeOffset.UtcNow - startedAt).TotalSeconds);
            int fps = Math.Max(1, s_session.captureArgs.targetFps > 0 ? s_session.captureArgs.targetFps : 30);
            int maxFrames = Mathf.CeilToInt(s_session.durationSeconds * fps);
            float nextFrameTime = s_session.frameSequenceNextIndex / (float)fps;
            if (s_session.frameSequenceNextIndex < maxFrames && elapsed >= nextFrameTime)
            {
                CaptureCameraFrameSequenceFrame(s_session, s_session.frameSequenceNextIndex);
                s_session.frameSequenceNextIndex++;
                PersistSession();
            }
        }

        private static void CaptureCameraFrameSequenceFrame(VideoBatchSessionData session, int frameIndex)
        {
            Camera camera = ResolveCaptureCamera(session.captureArgs);
            if (camera == null)
            {
                throw new InvalidOperationException($"Camera frame-sequence capture could not find camera source: {session.captureArgs.source}");
            }

            Vector2Int size = ResolveCaptureSize(session.captureArgs);
            int width = Mathf.Max(64, size.x > 0 ? size.x : 1920);
            int height = Mathf.Max(64, size.y > 0 ? size.y : 1080);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            CameraClearFlags previousClearFlags = camera.clearFlags;
            Rect previousRect = camera.rect;
            RenderTexture renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "AI_TestRun_CameraFrameSequence_RT",
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            Texture2D texture = null;
            try
            {
                renderTexture.Create();
                camera.targetTexture = renderTexture;
                camera.rect = new Rect(0f, 0f, 1f, 1f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                RenderTexture.active = renderTexture;
                renderTexture.DiscardContents();
                GL.Clear(true, true, camera.backgroundColor);
                camera.Render();
                texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                texture.Apply(false, false);

                string framePath = GetFrameSequencePath(session, frameIndex);
                string directory = Path.GetDirectoryName(framePath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllBytes(framePath, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.clearFlags = previousClearFlags;
                camera.rect = previousRect;
                RenderTexture.active = previousActive;
                if (texture != null)
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                }

                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }

        private static Camera ResolveCaptureCamera(TestRunVideoCaptureArgs args)
        {
            string source = args?.source;
            if (!string.IsNullOrWhiteSpace(source))
            {
                try
                {
                    GameObject tagged = GameObject.FindWithTag(source);
                    Camera taggedCamera = tagged == null ? null : tagged.GetComponent<Camera>();
                    if (taggedCamera != null)
                    {
                        return taggedCamera;
                    }
                }
                catch (UnityException)
                {
                }

                Camera[] cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
                for (int i = 0; i < cameras.Length; i++)
                {
                    if (string.Equals(cameras[i].name, source, StringComparison.OrdinalIgnoreCase))
                    {
                        return cameras[i];
                    }
                }
            }

            return Camera.main;
        }

        private static void PrepareFrameSequenceDirectory(VideoBatchSessionData session)
        {
            string directory = GetFrameSequenceDirectory(session);
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }

            Directory.CreateDirectory(directory);
        }

        private static string GetFrameSequenceDirectory(VideoBatchSessionData session)
        {
            string outputDirectory = Path.GetDirectoryName(session.outputPath) ?? string.Empty;
            string baseName = Path.GetFileNameWithoutExtension(session.outputPath);
            return Path.GetFullPath(Path.Combine(outputDirectory, "..", "FrameSequence", baseName));
        }

        private static string GetFrameSequencePath(VideoBatchSessionData session, int frameIndex)
        {
            return Path.Combine(GetFrameSequenceDirectory(session), $"frame_{frameIndex + 1:000000}.png");
        }

        private static void EncodeCameraFrameSequence(VideoBatchSessionData session)
        {
            if (session.frameSequenceNextIndex <= 0)
            {
                throw new InvalidOperationException("Camera frame-sequence capture produced no frames.");
            }

            string outputDirectory = Path.GetDirectoryName(session.outputPath);
            if (!string.IsNullOrWhiteSpace(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            float encodedFps = Mathf.Clamp(session.frameSequenceNextIndex / Mathf.Max(0.001f, session.durationSeconds), 1f, Math.Max(1, session.captureArgs.targetFps));
            string framePattern = Path.Combine(GetFrameSequenceDirectory(session), "frame_%06d.png");
            System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "ffmpeg",
                Arguments =
                    "-v error -y -framerate " + encodedFps.ToString("0.###", CultureInfo.InvariantCulture) +
                    " -start_number 1 -i " + QuoteProcessArgument(framePattern) +
                    " -c:v libx264 -pix_fmt yuv420p -movflags +faststart " + QuoteProcessArgument(session.outputPath),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(startInfo))
            {
                if (process == null)
                {
                    throw new InvalidOperationException("ffmpeg process did not start for camera frame-sequence encoding.");
                }

                if (!process.WaitForExit(60000))
                {
                    try
                    {
                        process.Kill();
                    }
                    catch
                    {
                    }

                    throw new TimeoutException("ffmpeg timed out while encoding camera frame sequence.");
                }

                string stderr = process.StandardError.ReadToEnd();
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException(string.IsNullOrWhiteSpace(stderr)
                        ? $"ffmpeg exited with code {process.ExitCode} while encoding camera frame sequence."
                        : stderr.Trim());
                }
            }
        }

        private static void ExtractCapturedFramesFromVideo(VideoBatchSessionData session)
        {
            if (session == null ||
                string.IsNullOrWhiteSpace(session.outputPath) ||
                !File.Exists(session.outputPath))
            {
                return;
            }

            float[] frameSeconds = ResolveFrameCaptureSeconds(session);
            if (IsCameraFrameSequenceCaptureMode(session.captureArgs.captureMode))
            {
                CopyCapturedFramesFromCameraFrameSequence(session, frameSeconds);
                return;
            }

            for (int i = 0; i < frameSeconds.Length; i++)
            {
                if (frameSeconds[i] > session.durationSeconds)
                {
                    continue;
                }

                string path = GetFrameCapturePath(session, i, frameSeconds[i]);
                if (!TryExtractFrameFromVideo(session.outputPath, path, frameSeconds[i], out string message))
                {
                    Debug.LogWarning($"[AIEditorRecordService] Failed to extract video frame {i + 1:00}: {message}");
                }
            }
        }

        private static void CopyCapturedFramesFromCameraFrameSequence(VideoBatchSessionData session, float[] frameSeconds)
        {
            int fps = Math.Max(1, session.captureArgs.targetFps > 0 ? session.captureArgs.targetFps : 30);
            int lastFrameIndex = Math.Max(0, session.frameSequenceNextIndex - 1);
            for (int i = 0; i < frameSeconds.Length; i++)
            {
                if (frameSeconds[i] > session.durationSeconds)
                {
                    continue;
                }

                int frameIndex = Mathf.Clamp(Mathf.RoundToInt(frameSeconds[i] * fps), 0, lastFrameIndex);
                string sourcePath = GetFrameSequencePath(session, frameIndex);
                if (!File.Exists(sourcePath))
                {
                    Debug.LogWarning($"[AIEditorRecordService] Camera frame-sequence key frame source missing: {sourcePath}");
                    continue;
                }

                string targetPath = GetFrameCapturePath(session, i, frameSeconds[i]);
                string directory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.Copy(sourcePath, targetPath, true);
            }
        }

        private static bool TryExtractFrameFromVideo(string videoPath, string framePath, float timeSeconds, out string message)
        {
            message = string.Empty;
            string directory = Path.GetDirectoryName(framePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            try
            {
                System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "ffmpeg",
                    Arguments =
                        "-v error -y -ss " + timeSeconds.ToString("0.###", CultureInfo.InvariantCulture) +
                        " -i " + QuoteProcessArgument(videoPath) +
                        " -frames:v 1 -update 1 " + QuoteProcessArgument(framePath),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        message = "ffmpeg process did not start.";
                        return false;
                    }

                    if (!process.WaitForExit(30000))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch
                        {
                        }

                        message = "ffmpeg timed out.";
                        return false;
                    }

                    string stderr = process.StandardError.ReadToEnd();
                    if (process.ExitCode != 0)
                    {
                        message = string.IsNullOrWhiteSpace(stderr) ? $"ffmpeg exited with code {process.ExitCode}." : stderr.Trim();
                        return false;
                    }
                }

                if (!File.Exists(framePath))
                {
                    // The recording can stop on a business signal before a configured
                    // safety frame point. Treat EOF frame misses as skipped artifacts.
                    return true;
                }

                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        private static string QuoteProcessArgument(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\\\"") + "\"";
        }

        private static string ValidatePostRecordingLogAssertions(VideoBatchSessionData session)
        {
            TestRunVideoCaptureArgs args = session?.captureArgs;
            if (args == null ||
                (string.IsNullOrWhiteSpace(args.logRequiredPatterns) &&
                 string.IsNullOrWhiteSpace(args.logForbiddenPatterns) &&
                 string.IsNullOrWhiteSpace(args.logMinRegex)))
            {
                return string.Empty;
            }

            string logPath = GetUnityLogPath(session);
            if (string.IsNullOrWhiteSpace(logPath) || !File.Exists(logPath))
            {
                return $"Video capture log assertions failed: Unity log not found: {logPath}";
            }

            string logText = ReadTextShared(logPath);
            string[] requiredPatterns = SplitLogPatterns(args.logRequiredPatterns);
            for (int i = 0; i < requiredPatterns.Length; i++)
            {
                if (logText.IndexOf(requiredPatterns[i], StringComparison.Ordinal) < 0)
                {
                    return $"Video capture log assertions failed: required pattern not found: {requiredPatterns[i]}";
                }
            }

            string[] forbiddenPatterns = SplitLogPatterns(args.logForbiddenPatterns);
            for (int i = 0; i < forbiddenPatterns.Length; i++)
            {
                if (logText.IndexOf(forbiddenPatterns[i], StringComparison.Ordinal) >= 0)
                {
                    return $"Video capture log assertions failed: forbidden pattern found: {forbiddenPatterns[i]}";
                }
            }

            if (!string.IsNullOrWhiteSpace(args.logMinRegex))
            {
                int minCount = Math.Max(1, args.logMinRegexCount);
                int count = Regex.Matches(logText, args.logMinRegex).Count;
                if (count < minCount)
                {
                    return $"Video capture log assertions failed: regex matched {count}, expected at least {minCount}: {args.logMinRegex}";
                }
            }

            return string.Empty;
        }

        private static string GetUnityLogPath(VideoBatchSessionData session)
        {
            string resultDirectory = Path.GetDirectoryName(session?.resultPath);
            return Path.GetFullPath(Path.Combine(resultDirectory ?? string.Empty, "UnityTestRunEditMode.log"));
        }

        private static string ReadTextShared(string path)
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                return reader.ReadToEnd();
            }
        }

        private static string[] SplitLogPatterns(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Array.Empty<string>();
            }

            string[] parts = value.Split(new[] { "\r\n", "\n", "|" }, StringSplitOptions.RemoveEmptyEntries);
            List<string> patterns = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                string pattern = parts[i].Trim();
                if (!string.IsNullOrWhiteSpace(pattern))
                {
                    patterns.Add(pattern);
                }
            }

            return patterns.ToArray();
        }

        private static IReadOnlyList<TestRunArtifactRef> CreateFrameArtifacts(VideoBatchSessionData session)
        {
            List<TestRunArtifactRef> artifacts = new List<TestRunArtifactRef>();
            float[] frameSeconds = ResolveFrameCaptureSeconds(session);
            if (session == null || frameSeconds.Length == 0)
            {
                return artifacts;
            }

            HashSet<int> captured = ParseIndexSet(session.capturedFrameIndicesCsv);
            for (int i = 0; i < frameSeconds.Length; i++)
            {
                if (!captured.Contains(i))
                {
                    continue;
                }

                string path = GetFrameCapturePath(session, i, frameSeconds[i]);
                if (!File.Exists(path))
                {
                    continue;
                }

                artifacts.Add(new TestRunArtifactRef
                {
                    id = $"{session.captureStep.stepId}-frame-{i + 1:00}",
                    kind = TestRunArtifactKind.Screenshot,
                    path = path,
                    description = $"Video frame capture at {frameSeconds[i]:0.##}s."
                });
            }

            return artifacts;
        }

        private static TestRunArtifactRef CreateTimelineArtifact(VideoBatchSessionData session, string failureReason)
        {
            if (session == null || session.captureStep == null)
            {
                return null;
            }

            string path = GetTimelinePath(session);
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, BuildVisualTimelineJson(session, failureReason ?? string.Empty), Encoding.UTF8);
            return new TestRunArtifactRef
            {
                id = session.captureStep.stepId + "-visual-timeline",
                kind = TestRunArtifactKind.Timeline,
                path = path,
                description = "Visual timeline aligned to the recorded video.",
                metadataJson = "{\"schema\":\"ai.testrun.visualTimeline\"}"
            };
        }

        private static IReadOnlyList<TestRunArtifactRef> CreateBattleLogArtifacts(VideoBatchSessionData session)
        {
            List<TestRunArtifactRef> artifacts = new List<TestRunArtifactRef>();
            if (session == null || session.captureStep == null)
            {
                return artifacts;
            }

            string[] sourcePaths = FindBattleEventLogsForSession(session);
            if (sourcePaths.Length == 0)
            {
                return artifacts;
            }

            string battleLogDirectory = GetBattleLogDirectory(session);
            Directory.CreateDirectory(battleLogDirectory);
            for (int i = 0; i < sourcePaths.Length; i++)
            {
                string sourcePath = sourcePaths[i];
                if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
                {
                    continue;
                }

                string fileName = SanitizeFileName(Path.GetFileNameWithoutExtension(sourcePath)) + ".jsonl";
                string destinationPath = Path.GetFullPath(Path.Combine(battleLogDirectory, fileName));
                CopyBattleLogWithRecordingTime(sourcePath, destinationPath, session);
                artifacts.Add(new TestRunArtifactRef
                {
                    id = $"{session.captureStep.stepId}-battle-log-{i + 1:00}",
                    kind = TestRunArtifactKind.Log,
                    path = destinationPath,
                    description = "Battle event JSONL aligned to recordingStartSeconds for visual quality checks.",
                    metadataJson = "{\"schema\":\"ai.battle.event\",\"protocolVersion\":\"0.1.0\"}"
                });
            }

            return artifacts;
        }

        private static void CopyBattleLogWithRecordingTime(string sourcePath, string destinationPath, VideoBatchSessionData session)
        {
            if (session == null ||
                string.IsNullOrWhiteSpace(session.recordingStartedAtUtc) ||
                !DateTimeOffset.TryParse(session.recordingStartedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset recordingStartedAt))
            {
                File.Copy(sourcePath, destinationPath, true);
                return;
            }

            string[] lines = File.ReadAllLines(sourcePath, Encoding.UTF8);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                sb.AppendLine(InjectRecordingRelativeTime(lines[i], recordingStartedAt));
            }

            File.WriteAllText(destinationPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static string InjectRecordingRelativeTime(string line, DateTimeOffset recordingStartedAt)
        {
            if (string.IsNullOrWhiteSpace(line) || line.IndexOf("\"timeSeconds\"", StringComparison.Ordinal) >= 0)
            {
                return line;
            }

            const string timestampKey = "\"timestampUtc\":\"";
            int valueStart = line.IndexOf(timestampKey, StringComparison.Ordinal);
            if (valueStart < 0)
            {
                return line;
            }

            valueStart += timestampKey.Length;
            int valueEnd = line.IndexOf('"', valueStart);
            if (valueEnd <= valueStart)
            {
                return line;
            }

            string timestampText = line.Substring(valueStart, valueEnd - valueStart);
            if (!DateTimeOffset.TryParse(timestampText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset eventTimestamp))
            {
                return line;
            }

            double timeSeconds = Math.Max(0, (eventTimestamp - recordingStartedAt).TotalSeconds);
            int insertIndex = valueEnd + 1;
            return line.Insert(
                insertIndex,
                $",\"timeSeconds\":{timeSeconds.ToString("0.####", CultureInfo.InvariantCulture)},\"timeSource\":\"recordingTimestampUtc\"");
        }

        private static string[] FindBattleEventLogsForSession(VideoBatchSessionData session)
        {
            string repoRoot = ResolveRepoRoot();
            string battleReportsRoot = Path.Combine(repoRoot, "Generated", "BattleReports");
            if (!Directory.Exists(battleReportsRoot))
            {
                return Array.Empty<string>();
            }

            DateTimeOffset startedAtUtc = DateTimeOffset.MinValue;
            DateTimeOffset.TryParse(session.recordingStartedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out startedAtUtc);
            string[] paths = Directory.GetFiles(battleReportsRoot, "*_event_log.jsonl", SearchOption.AllDirectories);
            List<string> result = new List<string>();
            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                DateTimeOffset lastWriteUtc = new DateTimeOffset(File.GetLastWriteTimeUtc(path));
                if (startedAtUtc != DateTimeOffset.MinValue && lastWriteUtc < startedAtUtc.AddSeconds(-2))
                {
                    continue;
                }

                result.Add(path);
            }

            result.Sort(StringComparer.Ordinal);
            return result.ToArray();
        }

        private static string GetBattleLogDirectory(VideoBatchSessionData session)
        {
            string resultDirectory = Path.GetDirectoryName(session.resultPath);
            return Path.GetFullPath(Path.Combine(resultDirectory ?? string.Empty, "Artifacts", "BattleLog"));
        }

        private static string ResolveRepoRoot()
        {
            DirectoryInfo current = new DirectoryInfo(Path.GetFullPath(Application.dataPath));
            while (current != null)
            {
                string docsReadmePath = Path.Combine(current.FullName, "Docs", "README.md");
                string gameProjectPath = Path.Combine(current.FullName, "Game", "UnityProject");
                if (File.Exists(docsReadmePath) && Directory.Exists(gameProjectPath))
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            string unityProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return Path.GetFullPath(Path.Combine(unityProjectRoot, "..", ".."));
        }

        private static string GetTimelinePath(VideoBatchSessionData session)
        {
            string resultDirectory = Path.GetDirectoryName(session.resultPath);
            string baseName = string.IsNullOrWhiteSpace(session.captureArgs?.artifactName)
                ? GetArtifactBaseName(session.captureStep, session.captureArgs)
                : session.captureArgs.artifactName.Trim();
            string safeBaseName = SanitizeFileName(baseName);
            return Path.GetFullPath(Path.Combine(resultDirectory ?? string.Empty, "Artifacts", "Timeline", safeBaseName + "_visual_timeline.json"));
        }

        private static string BuildVisualTimelineJson(VideoBatchSessionData session, string failureReason)
        {
            StringBuilder sb = new StringBuilder(4096);
            sb.Append('{');
            AppendJsonField(sb, "schema", "ai.testrun.visualTimeline"); sb.Append(',');
            AppendJsonField(sb, "protocolVersion", TestRunProtocol.CurrentVersion); sb.Append(',');
            AppendJsonField(sb, "requestId", session.request?.requestId ?? string.Empty); sb.Append(',');
            AppendJsonField(sb, "captureStepId", session.captureStep?.stepId ?? string.Empty); sb.Append(',');
            AppendJsonField(sb, "timeBase", "recordingStartSeconds"); sb.Append(',');
            AppendJsonField(sb, "recordingStartedAtUtc", session.recordingStartedAtUtc ?? string.Empty); sb.Append(',');
            AppendJsonField(sb, "durationSeconds", session.durationSeconds); sb.Append(',');
            AppendJsonField(sb, "videoPath", session.outputPath ?? string.Empty); sb.Append(',');
            AppendJsonField(sb, "failureReason", failureReason ?? string.Empty); sb.Append(',');
            sb.Append("\"events\":[");
            bool wrote = false;
            AppendTimelineEvent(sb, ref wrote, "recording.start", "Recording started", 0f, false, "capture");
            AppendFrameCaptureEvents(sb, ref wrote, session);
            AppendBattleInputEvents(sb, ref wrote, session);
            AppendStopSignalEvent(sb, ref wrote, session);
            AppendTimelineEvent(sb, ref wrote, "recording.end", "Recording ended", Math.Max(0f, session.durationSeconds), false, "capture");
            sb.Append(']');
            sb.Append('}');
            return sb.ToString();
        }

        private static void AppendFrameCaptureEvents(StringBuilder sb, ref bool wrote, VideoBatchSessionData session)
        {
            float[] frameSeconds = ResolveFrameCaptureSeconds(session);
            HashSet<int> captured = ParseIndexSet(session.capturedFrameIndicesCsv);
            for (int i = 0; i < frameSeconds.Length; i++)
            {
                if (captured.Contains(i))
                {
                    AppendTimelineEvent(sb, ref wrote, "recording.frame", $"Captured frame {i + 1:00}", frameSeconds[i], false, "capture.frame");
                }
            }
        }

        private static void AppendBattleInputEvents(StringBuilder sb, ref bool wrote, VideoBatchSessionData session)
        {
            PlayFlowPrepareCaptureArgs prepareArgs = FindPlayFlowPrepareArgs(session);
            if (prepareArgs == null)
            {
                return;
            }

            int inputCount = ResolveBattleInputCount(prepareArgs);
            if (inputCount <= 0)
            {
                return;
            }

            float interval = Math.Max(0.05f, ResolveBattleInputInterval(prepareArgs));
            float firstInput = Math.Max(0f,
                prepareArgs.clickDelaySeconds +
                prepareArgs.battleDemoStartDelaySeconds +
                ResolveBattleInputInitialDelay(prepareArgs) +
                (session.captureArgs?.frameCaptureInputStartOffsetSeconds ?? 0f));
            string[] scenarioIds = SplitTokens(prepareArgs.battleDemoScenarioSequence);
            for (int inputIndex = 0; inputIndex < inputCount; inputIndex++)
            {
                float timeSeconds = firstInput + inputIndex * interval;
                if (timeSeconds > session.durationSeconds + 0.5f)
                {
                    continue;
                }

                string scenarioId = inputIndex < scenarioIds.Length ? scenarioIds[inputIndex] : string.Empty;
                string name = string.IsNullOrWhiteSpace(scenarioId) ? $"Battle input {inputIndex + 1}" : $"Battle input {inputIndex + 1}: {scenarioId}";
                AppendTimelineEvent(sb, ref wrote, "battle.input", name, timeSeconds, false, "battle.input.estimated", -0.12f, 0.8f, 0.002f);
            }
        }

        private static void AppendStopSignalEvent(StringBuilder sb, ref bool wrote, VideoBatchSessionData session)
        {
            string key = session?.captureArgs?.stopSignalKey;
            if (string.IsNullOrWhiteSpace(key) || !EditorPrefs.HasKey(key) ||
                string.IsNullOrWhiteSpace(session.recordingStartedAtUtc) ||
                !DateTimeOffset.TryParse(session.recordingStartedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset startedAt))
            {
                return;
            }

            string value = EditorPrefs.GetString(key, string.Empty);
            if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset signaledAt))
            {
                return;
            }

            float timeSeconds = (float)Math.Max(0, (signaledAt - startedAt).TotalSeconds);
            AppendTimelineEvent(sb, ref wrote, "recording.stopSignal", "Stop signal received", timeSeconds, false, "capture.stop");
        }

        private static void AppendTimelineEvent(
            StringBuilder sb,
            ref bool wrote,
            string eventType,
            string name,
            float timeSeconds,
            bool visualCheck,
            string tag,
            float windowStartOffset = 0f,
            float windowEndOffset = 1f,
            float minMotion = 0.001f)
        {
            if (wrote)
            {
                sb.Append(',');
            }

            wrote = true;
            sb.Append('{');
            AppendJsonField(sb, "eventType", eventType); sb.Append(',');
            AppendJsonField(sb, "name", name); sb.Append(',');
            AppendJsonField(sb, "timeSeconds", Math.Max(0f, timeSeconds)); sb.Append(',');
            AppendJsonField(sb, "visualCheck", visualCheck); sb.Append(',');
            AppendJsonField(sb, "tag", tag ?? string.Empty); sb.Append(',');
            AppendJsonField(sb, "windowStartOffset", windowStartOffset); sb.Append(',');
            AppendJsonField(sb, "windowEndOffset", windowEndOffset); sb.Append(',');
            AppendJsonField(sb, "minMotion", minMotion);
            sb.Append('}');
        }

        private static string GetFrameCapturePath(VideoBatchSessionData session, int index, float seconds)
        {
            string resultDirectory = Path.GetDirectoryName(session.resultPath);
            string baseName = string.IsNullOrWhiteSpace(session.captureArgs.frameArtifactName)
                ? GetArtifactBaseName(session.captureStep, session.captureArgs)
                : session.captureArgs.frameArtifactName.Trim();
            string safeBaseName = SanitizeFileName(baseName);
            string fileName = $"{safeBaseName}_frame_{index + 1:00}_{Mathf.RoundToInt(seconds * 1000f):00000}ms.png";
            return Path.GetFullPath(Path.Combine(resultDirectory ?? string.Empty, "Artifacts", "Frames", fileName));
        }

        private static float[] ParseFrameCaptureSeconds(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Array.Empty<float>();
            }

            string[] parts = value.Split(new[] { ',', '|', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<float> seconds = new List<float>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) && parsed >= 0f)
                {
                    seconds.Add(parsed);
                }
            }

            seconds.Sort();
            return seconds.ToArray();
        }

        private static float[] ResolveFrameCaptureSeconds(VideoBatchSessionData session)
        {
            if (session?.captureArgs == null)
            {
                return Array.Empty<float>();
            }

            List<float> seconds = new List<float>(ParseFrameCaptureSeconds(session.captureArgs.frameCaptureSeconds));
            if (IsFrameCaptureProfileEnabled(session.captureArgs, "battle-input-bursts"))
            {
                AddBattleInputBurstFrameSeconds(session, seconds);
            }

            seconds.Sort();
            for (int i = seconds.Count - 1; i > 0; i--)
            {
                if (Math.Abs(seconds[i] - seconds[i - 1]) < 0.001f)
                {
                    seconds.RemoveAt(i);
                }
            }

            return seconds.ToArray();
        }

        private static bool IsFrameCaptureProfileEnabled(TestRunVideoCaptureArgs args, string profile)
        {
            return args != null &&
                   !string.IsNullOrWhiteSpace(args.frameCaptureProfile) &&
                   args.frameCaptureProfile.IndexOf(profile, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void AddBattleInputBurstFrameSeconds(VideoBatchSessionData session, List<float> seconds)
        {
            PlayFlowPrepareCaptureArgs prepareArgs = FindPlayFlowPrepareArgs(session);
            if (prepareArgs == null)
            {
                return;
            }

            int inputCount = ResolveBattleInputCount(prepareArgs);
            if (inputCount <= 0)
            {
                return;
            }

            float interval = Math.Max(0.05f, ResolveBattleInputInterval(prepareArgs));
            float firstInput = Math.Max(0f,
                prepareArgs.clickDelaySeconds +
                prepareArgs.battleDemoStartDelaySeconds +
                ResolveBattleInputInitialDelay(prepareArgs) +
                session.captureArgs.frameCaptureInputStartOffsetSeconds);
            float[] offsets = ParseFrameCaptureOffsets(string.IsNullOrWhiteSpace(session.captureArgs.frameCaptureInputOffsets)
                ? "-0.18,-0.1,-0.04,0,0.04,0.08,0.14,0.22"
                : session.captureArgs.frameCaptureInputOffsets);

            for (int inputIndex = 0; inputIndex < inputCount; inputIndex++)
            {
                float center = firstInput + inputIndex * interval;
                for (int offsetIndex = 0; offsetIndex < offsets.Length; offsetIndex++)
                {
                    float value = center + offsets[offsetIndex];
                    if (value >= 0f && value <= session.durationSeconds + 0.5f)
                    {
                        seconds.Add(value);
                    }
                }
            }
        }

        private static float[] ParseFrameCaptureOffsets(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Array.Empty<float>();
            }

            string[] parts = value.Split(new[] { ',', '|', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<float> offsets = new List<float>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                {
                    offsets.Add(parsed);
                }
            }

            offsets.Sort();
            return offsets.ToArray();
        }

        private static PlayFlowPrepareCaptureArgs FindPlayFlowPrepareArgs(VideoBatchSessionData session)
        {
            TestRunStepRequest[] steps = session?.request?.steps;
            if (steps == null)
            {
                return null;
            }

            for (int i = Math.Min(session.captureStepIndex - 1, steps.Length - 1); i >= 0; i--)
            {
                TestRunStepRequest step = steps[i];
                if (step == null ||
                    !string.Equals(step.command, "editor.invokeStatic", StringComparison.Ordinal) ||
                    string.IsNullOrWhiteSpace(step.target) ||
                    step.target.IndexOf("PlayFlowVideoAutomation::PrepareHomeLobbyEntryBattleClick", StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                try
                {
                    return JsonUtility.FromJson<PlayFlowPrepareCaptureArgs>(step.argsJson ?? string.Empty);
                }
                catch
                {
                    return null;
                }
            }

            return null;
        }

        private static int ResolveBattleInputCount(PlayFlowPrepareCaptureArgs args)
        {
            int scenarioCount = CountTokens(args.battleDemoScenarioSequence);
            if (scenarioCount > 0)
            {
                return scenarioCount;
            }

            int inputCount = CountTokens(args.battleInputSequence);
            return args.autoBattleUntilEnd ? Math.Max(inputCount, Math.Min(Math.Max(1, args.maxAutoBattleTurns), 12)) : inputCount;
        }

        private static float ResolveBattleInputInterval(PlayFlowPrepareCaptureArgs args)
        {
            return CountTokens(args.battleDemoScenarioSequence) > 0 && args.battleScenarioSegmentIntervalSeconds > 0f
                ? args.battleScenarioSegmentIntervalSeconds
                : args.battleInputIntervalSeconds;
        }

        private static float ResolveBattleInputInitialDelay(PlayFlowPrepareCaptureArgs args)
        {
            return CountTokens(args.battleDemoScenarioSequence) > 0 && args.battleScenarioSegmentInputDelaySeconds > 0f
                ? args.battleScenarioSegmentInputDelaySeconds
                : args.battleInputInitialDelaySeconds;
        }

        private static int CountTokens(string value)
        {
            return SplitTokens(value).Length;
        }

        private static string[] SplitTokens(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? Array.Empty<string>()
                : value.Split(new[] { ',', ';', '|', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static HashSet<int> ParseIndexSet(string value)
        {
            HashSet<int> set = new HashSet<int>();
            if (string.IsNullOrWhiteSpace(value))
            {
                return set;
            }

            string[] parts = value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    set.Add(parsed);
                }
            }

            return set;
        }

        private static string FormatIndexSet(HashSet<int> set)
        {
            List<int> values = new List<int>(set);
            values.Sort();
            return string.Join(",", values);
        }

        private static string SanitizeFileName(string value)
        {
            string text = string.IsNullOrWhiteSpace(value) ? "video" : value.Trim();
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++)
            {
                text = text.Replace(invalid[i], '_');
            }

            return string.IsNullOrWhiteSpace(text) ? "video" : text;
        }

        private static Vector2Int ResolveCaptureSize(TestRunVideoCaptureArgs args)
        {
            int width = args.width > 0 ? args.width : 0;
            int height = args.height > 0 ? args.height : 0;

            if (width > 0 && height > 0)
            {
                return new Vector2Int(width, height);
            }

            Vector2 gameViewSize = GetMainGameViewTargetSize();
            if (width <= 0)
            {
                width = Mathf.RoundToInt(gameViewSize.x);
            }

            if (height <= 0)
            {
                height = Mathf.RoundToInt(gameViewSize.y);
            }

            if (width <= 0)
            {
                width = Screen.width;
            }

            if (height <= 0)
            {
                height = Screen.height;
            }

            return new Vector2Int(Mathf.Max(0, width), Mathf.Max(0, height));
        }

        private static void AppendJsonField(StringBuilder sb, string key, string value)
        {
            AppendJsonString(sb, key);
            sb.Append(':');
            AppendJsonString(sb, value ?? string.Empty);
        }

        private static void AppendJsonField(StringBuilder sb, string key, bool value)
        {
            AppendJsonString(sb, key);
            sb.Append(':').Append(value ? "true" : "false");
        }

        private static void AppendJsonField(StringBuilder sb, string key, float value)
        {
            AppendJsonString(sb, key);
            sb.Append(':').Append(value.ToString("0.####", CultureInfo.InvariantCulture));
        }

        private static void AppendJsonString(StringBuilder sb, string value)
        {
            sb.Append('"');
            string text = value ?? string.Empty;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        private static Vector2 GetMainGameViewTargetSize()
        {
            Type gameViewType = Type.GetType("UnityEditor.GameView,UnityEditor");
            MethodInfo getSizeMethod = gameViewType?.GetMethod("GetMainGameViewTargetSize", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            object result = getSizeMethod?.Invoke(null, null);
            return result is Vector2 vector ? vector : Vector2.zero;
        }

        private static string ResolveArtifactPath(AIEditorTestRunContext context, TestRunStepRequest step, TestRunVideoCaptureArgs args)
        {
            string artifactBaseName = GetArtifactBaseName(step, args);
            string fileName = artifactBaseName + GetExtension(args.outputKind);
            if (!string.IsNullOrWhiteSpace(context?.ResultDirectory))
            {
                return Path.GetFullPath(Path.Combine(context.ResultDirectory, "Artifacts", "Video", fileName));
            }

            return context.ResolveFileSystemPath(Path.Combine("Generated", "Reports", "TestRun", "Artifacts", "Video", fileName));
        }

        private static string GetRecorderOutputPath(string expectedOutputPath)
        {
            if (string.IsNullOrWhiteSpace(expectedOutputPath))
            {
                return expectedOutputPath;
            }

            string extension = Path.GetExtension(expectedOutputPath);
            if (string.Equals(extension, ".mp4", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(extension, ".webm", StringComparison.OrdinalIgnoreCase))
            {
                return expectedOutputPath.Substring(0, expectedOutputPath.Length - extension.Length);
            }

            return expectedOutputPath;
        }

        private static int FindAsyncCaptureStepIndex(TestRunRequest request)
        {
            TestRunStepRequest[] steps = request.steps ?? Array.Empty<TestRunStepRequest>();
            int found = -1;
            for (int i = 0; i < steps.Length; i++)
            {
                if (!string.Equals(steps[i]?.command, "capture.video", StringComparison.Ordinal))
                {
                    continue;
                }

                TestRunVideoCaptureArgs args = ParseArgs(steps[i]);
                if (!string.Equals(NormalizeAction(args.action), "oneshot", StringComparison.Ordinal))
                {
                    continue;
                }

                if (found >= 0)
                {
                    return -1;
                }

                found = i;
            }

            return found;
        }

        private static float GetDurationSeconds(TestRunVideoCaptureArgs args)
        {
            return args != null && args.durationSeconds > 0 ? args.durationSeconds : 3f;
        }

        private static double GetTimeoutSeconds(TestRunStepRequest step, TestRunVideoCaptureArgs args)
        {
            if (args != null && args.timeoutMs > 0)
            {
                return Math.Max(5, args.timeoutMs / 1000.0);
            }

            if (step != null && step.timeoutMs > 0)
            {
                return Math.Max(5, step.timeoutMs / 1000.0);
            }

            return Math.Max(10, GetDurationSeconds(args) + 10);
        }

        private static string NormalizeAction(string action)
        {
            if (string.IsNullOrWhiteSpace(action))
            {
                return "oneshot";
            }

            return action.Replace("-", string.Empty).Replace("_", string.Empty).Trim().ToLowerInvariant();
        }

        private static string GetArtifactBaseName(TestRunStepRequest step, TestRunVideoCaptureArgs args)
        {
            if (!string.IsNullOrWhiteSpace(args.artifactName))
            {
                return args.artifactName;
            }

            if (!string.IsNullOrWhiteSpace(args.profileId))
            {
                return args.profileId;
            }

            return string.IsNullOrWhiteSpace(step?.stepId) ? "capture-video" : step.stepId;
        }

        private static string GetExtension(string outputKind)
        {
            if (string.Equals(outputKind, "webm", StringComparison.OrdinalIgnoreCase))
            {
                return ".webm";
            }

            return ".mp4";
        }

        private static string BuildArtifactDescription(string action, bool recorderInstalled)
        {
            string suffix = recorderInstalled ? "Recorder package detected." : "Recorder package missing.";
            return $"Video capture request ({action}). {suffix}";
        }

        private static void TrySetMovieOutputFormat(object movieSettings, string outputKind)
        {
            PropertyInfo property = movieSettings.GetType().GetProperty("OutputFormat", BindingFlags.Public | BindingFlags.Instance);
            if (property == null || !property.CanWrite || property.PropertyType == null || !property.PropertyType.IsEnum)
            {
                return;
            }

            string enumName = string.Equals(outputKind, "webm", StringComparison.OrdinalIgnoreCase) ? "WebM" : "MP4";
            try
            {
                object enumValue = Enum.Parse(property.PropertyType, enumName, true);
                property.SetValue(movieSettings, enumValue);
            }
            catch
            {
            }
        }

        private static void SetProperty(object target, string propertyName, object value)
        {
            if (!TrySetProperty(target, propertyName, value))
            {
                throw new InvalidOperationException($"Property {propertyName} is not writable on {target?.GetType().FullName}.");
            }
        }

        private static bool TrySetProperty(object target, string propertyName, object value)
        {
            PropertyInfo property = target?.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
            if (property == null || !property.CanWrite)
            {
                return false;
            }

            property.SetValue(target, value);
            return true;
        }

        private static bool TrySetEnumProperty(object target, string propertyName, string enumName)
        {
            PropertyInfo property = target?.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
            if (property == null || !property.CanWrite || property.PropertyType == null || !property.PropertyType.IsEnum)
            {
                return false;
            }

            try
            {
                object enumValue = Enum.Parse(property.PropertyType, enumName, true);
                property.SetValue(target, enumValue);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static object Invoke(object target, string methodName, params object[] args)
        {
            MethodInfo method = target?.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
            if (method == null)
            {
                throw new MissingMethodException(target?.GetType().FullName, methodName);
            }

            return method.Invoke(target, args);
        }

        private static bool InvokeBool(object target, string methodName)
        {
            object value = Invoke(target, methodName);
            return value is bool boolValue && boolValue;
        }

        private static void PersistSession()
        {
            if (s_session == null)
            {
                SessionState.EraseString(SessionStateKey);
                return;
            }

            SessionState.SetString(SessionStateKey, JsonUtility.ToJson(s_session));
        }

        private static void RestoreSession()
        {
            if (s_session != null)
            {
                return;
            }

            string json = SessionState.GetString(SessionStateKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
            {
                return;
            }

            s_session = JsonUtility.FromJson<VideoBatchSessionData>(json);
        }

        private static void ClearSession()
        {
            s_runtimeController = null;
            s_session = null;
            SessionState.EraseString(SessionStateKey);
        }

        private static void ClearLiveSession()
        {
            s_liveRuntimeController = null;
            s_liveSession = null;
        }

        private static void ExitIfBatchMode(int exitCode)
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        [Serializable]
        private sealed class VideoBatchSessionData
        {
            public TestRunRequest request;
            public string resultPath;
            public string outputPath;
            public string startedAtUtc;
            public string recordingStartedAtUtc;
            public string timeoutAtUtc;
            public string phase;
            public int captureStepIndex;
            public float durationSeconds;
            public string immediateMessage;
            public bool immediateFinalize;
            public TestRunStepRequest captureStep;
            public TestRunVideoCaptureArgs captureArgs;
            public TestRunStepResult[] stepResults;
            public string capturedFrameIndicesCsv;
            public int frameSequenceNextIndex;
        }

        [Serializable]
        private sealed class LiveVideoSessionData
        {
            public string outputPath;
            public string startedAtUtc;
            public TestRunVideoCaptureArgs captureArgs;
        }

        [Serializable]
        private sealed class PlayFlowPrepareCaptureArgs
        {
            public float clickDelaySeconds = 1.2f;
            public float battleDemoStartDelaySeconds = 0.8f;
            public float battleInputInitialDelaySeconds = 0.8f;
            public float battleInputIntervalSeconds = 0.55f;
            public string battleInputSequence = "";
            public bool autoBattleUntilEnd;
            public int maxAutoBattleTurns = 120;
            public string battleDemoScenarioSequence = "";
            public float battleScenarioSegmentInputDelaySeconds = 0.35f;
            public float battleScenarioSegmentIntervalSeconds = 1.65f;
        }
    }
}
