using System;
using System.IO;
using AI.TestRun.Core;

namespace AI.TestRun.Editor
{
    public static class AIEditorTestRunPaths
    {
        public static string ChangeExtension(string path, string extension)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Path is required.", nameof(path));
            }

            if (string.IsNullOrWhiteSpace(extension))
            {
                throw new ArgumentException("Extension is required.", nameof(extension));
            }

            return Path.ChangeExtension(path, extension.TrimStart('.'));
        }

        public static TestRunArtifactRef Artifact(string id, TestRunArtifactKind kind, string path, string description)
        {
            return new TestRunArtifactRef
            {
                id = id,
                kind = kind,
                path = path,
                description = description
            };
        }

        public static TestRunArtifactRef Artifact(string id, TestRunArtifactKind kind, string path, string description, string metadataJson)
        {
            return new TestRunArtifactRef
            {
                id = id,
                kind = kind,
                path = path,
                description = description,
                metadataJson = metadataJson
            };
        }
    }
}
