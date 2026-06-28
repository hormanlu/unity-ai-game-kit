using System;

namespace AI.TestRun.Core
{
    [Serializable]
    public sealed class TestRunArtifactRef
    {
        public string id;
        public TestRunArtifactKind kind;
        public string path;
        public string description;
        public string metadataJson;
    }

    [Serializable]
    public sealed class TestRunStepRequest
    {
        public string stepId;
        public string command;
        public string target;
        public string argsJson;
        public int timeoutMs;
    }

    [Serializable]
    public sealed class TestRunStepResult
    {
        public string stepId;
        public string command;
        public TestRunStatus status;
        public string message;
        public double durationSeconds;
        public TestRunArtifactRef[] artifacts;
    }

    [Serializable]
    public sealed class TestRunSummary
    {
        public int total;
        public int passed;
        public int failed;
        public int skipped;
        public int inconclusive;
        public double durationSeconds;
    }

    [Serializable]
    public sealed class TestRunVideoCaptureArgs
    {
        public string action = "oneShot";
        public string profileId;
        public string presetPath;
        public string outputKind = "mp4";
        public int width;
        public int height;
        public int targetFps = 30;
        public float durationSeconds = 3f;
        public int timeoutMs;
        public string captureMode = "gameView";
        public string source = "mainCamera";
        public string artifactName;
        public bool captureAudio;
        public bool keepImageSequence;
        public string frameCaptureSeconds;
        public string frameCaptureProfile;
        public string frameCaptureInputOffsets;
        public float frameCaptureInputStartOffsetSeconds;
        public string frameArtifactName;
        public string startSignalKey;
        public string stopSignalKey;
        public float stopSignalTailSeconds = 2f;
        public string logRequiredPatterns;
        public string logForbiddenPatterns;
        public string logMinRegex;
        public int logMinRegexCount;
    }

    [Serializable]
    public sealed class TestRunVideoArtifactMetadata
    {
        public string profileId;
        public string outputKind;
        public int width;
        public int height;
        public int fps;
        public double durationSec;
        public string triggerMode;
        public string captureMode;
        public string source;
        public string action;
        public string presetPath;
        public bool recorderPackageInstalled;
        public bool outputFileExists;
        public string failureReason;
    }
}
