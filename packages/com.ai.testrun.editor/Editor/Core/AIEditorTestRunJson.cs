using System;
using System.IO;
using AI.TestRun.Core;
using UnityEngine;

namespace AI.TestRun.Editor
{
    public static class AIEditorTestRunJson
    {
        public static T Read<T>(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("JSON path is required.", nameof(path));
            }

            return JsonUtility.FromJson<T>(File.ReadAllText(path));
        }

        public static void WriteResult(string path, TestRunResult result, bool prettyPrint = true)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("JSON path is required.", nameof(path));
            }

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, JsonUtility.ToJson(result, prettyPrint));
        }
    }
}
