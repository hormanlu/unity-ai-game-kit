using System;
using System.IO;
using UnityEngine;

namespace AI.TestRun.Editor
{
    public sealed class AIEditorTestRunContext
    {
        public AIEditorTestRunContext(string resultPath)
        {
            ResultPath = Path.GetFullPath(resultPath);
            ResultDirectory = Path.GetDirectoryName(ResultPath);
            ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            WorkspaceRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
        }

        public string WorkspaceRoot { get; }

        public string ProjectRoot { get; }

        public string ResultPath { get; }

        public string ResultDirectory { get; }

        public string ResolveFileSystemPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            if (Path.IsPathRooted(path))
            {
                return Path.GetFullPath(path);
            }

            if (path.StartsWith("Assets/", StringComparison.Ordinal) || path.StartsWith("Assets\\", StringComparison.Ordinal))
            {
                return Path.GetFullPath(Path.Combine(ProjectRoot, path));
            }

            return Path.GetFullPath(Path.Combine(WorkspaceRoot, path));
        }
    }
}
