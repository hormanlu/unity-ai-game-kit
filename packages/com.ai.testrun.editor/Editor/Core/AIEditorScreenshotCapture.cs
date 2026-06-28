using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace AI.TestRun.Editor
{
    internal static class AIEditorScreenshotCapture
    {
        public static string CaptureOrWriteFallback(string path)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (TryInvokeScreenCapture(path))
            {
                return "ScreenCapture.CaptureScreenshot requested.";
            }

            WriteFallbackPng(path);
            return "ScreenCapture unavailable; wrote TestRun fallback PNG.";
        }

        private static bool TryInvokeScreenCapture(string path)
        {
            try
            {
                Type screenCaptureType = Type.GetType("UnityEngine.ScreenCapture, UnityEngine.CoreModule");
                MethodInfo method = screenCaptureType?.GetMethod(
                    "CaptureScreenshot",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new[] { typeof(string) },
                    null);
                if (method == null)
                {
                    return false;
                }

                method.Invoke(null, new object[] { path });
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[TestRun] ScreenCapture unavailable, using fallback PNG. {exception.Message}");
                return false;
            }
        }

        private static void WriteFallbackPng(string path)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGB24, false);
            try
            {
                texture.SetPixel(0, 0, Color.black);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
