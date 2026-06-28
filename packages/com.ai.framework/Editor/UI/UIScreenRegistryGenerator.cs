using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AI.Framework.UI;
using AI.UI;
using UnityEditor;
using UnityEngine;

namespace AI.Framework.Editor.UI
{
    public static class UIScreenRegistryGenerator
    {
        private const string GeneratedPath = "Assets/Scripts/Runtime/UI/UIScreenRegistry.generated.cs";
        private const string DefaultGeneratedNamespace = "Game.Runtime";

        public static void Generate()
        {
            List<Entry> entries = CollectEntries(out List<string> errors, out List<string> warnings);
            if (errors.Count > 0)
            {
                foreach (string error in errors)
                {
                    Debug.LogError(error);
                }

                throw new InvalidOperationException($"UI screen registry generation failed with {errors.Count} error(s).");
            }

            WriteGeneratedRegistry(entries);
            AssetDatabase.Refresh();

            foreach (string warning in warnings)
            {
                Debug.LogWarning(warning);
            }

            Debug.Log($"Generated UI screen registry: {GeneratedPath}. Screens: {entries.Count}.");
        }

        public static void Validate()
        {
            CollectEntries(out List<string> errors, out List<string> warnings);
            foreach (string warning in warnings)
            {
                Debug.LogWarning(warning);
            }

            if (errors.Count > 0)
            {
                foreach (string error in errors)
                {
                    Debug.LogError(error);
                }

                throw new InvalidOperationException($"UI screen registry validation failed with {errors.Count} error(s).");
            }

            Debug.Log("UI screen registry validation passed.");
        }

        private static List<Entry> CollectEntries(out List<string> errors, out List<string> warnings)
        {
            errors = new List<string>();
            warnings = new List<string>();
            var entries = new List<Entry>();
            var assetKeys = new Dictionary<string, Type>(StringComparer.Ordinal);

            foreach (Type screenType in TypeCache.GetTypesDerivedFrom<ScreenBase>().OrderBy(type => type.FullName, StringComparer.Ordinal))
            {
                if (screenType.IsAbstract || screenType.IsGenericTypeDefinition)
                {
                    continue;
                }

                Type panelType = FindPanelType(screenType);
                UIScreenAttribute attribute = (UIScreenAttribute)Attribute.GetCustomAttribute(screenType, typeof(UIScreenAttribute));
                if (attribute == null)
                {
                    errors.Add($"{screenType.FullName} inherits ScreenBase<TPanel> but is missing [UIScreen(\"key\")].");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(attribute.AssetKey))
                {
                    errors.Add($"{screenType.FullName} has an empty [UIScreen] asset key.");
                    continue;
                }

                if (panelType == null || !typeof(PanelBase).IsAssignableFrom(panelType))
                {
                    errors.Add($"{screenType.FullName} must inherit ScreenBase<TPanel> where TPanel inherits PanelBase.");
                    continue;
                }

                if (assetKeys.TryGetValue(attribute.AssetKey, out Type duplicateType))
                {
                    errors.Add($"Duplicate UI asset key '{attribute.AssetKey}' on {screenType.FullName} and {duplicateType.FullName}.");
                    continue;
                }

                assetKeys.Add(attribute.AssetKey, screenType);
                ValidatePrefabReference(attribute.AssetKey, panelType, warnings);
                entries.Add(new Entry(screenType, panelType, attribute));
            }

            return entries;
        }

        private static Type FindPanelType(Type screenType)
        {
            Type current = screenType;
            while (current != null)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(ScreenBase<>))
                {
                    return current.GetGenericArguments()[0];
                }

                current = current.BaseType;
            }

            return null;
        }

        private static void ValidatePrefabReference(string assetKey, Type panelType, List<string> warnings)
        {
            if (!assetKey.StartsWith("Assets/", StringComparison.Ordinal))
            {
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetKey);
            if (prefab == null)
            {
                warnings.Add($"UI asset path '{assetKey}' was not found as a prefab asset.");
                return;
            }

            if (prefab.GetComponent(panelType) == null && prefab.GetComponentInChildren(panelType, true) == null)
            {
                warnings.Add($"UI prefab '{assetKey}' does not contain panel component {panelType.FullName}.");
            }
        }

        private static void WriteGeneratedRegistry(IReadOnlyList<Entry> entries)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GeneratedPath));
            var builder = new StringBuilder();
            builder.AppendLine("// <auto-generated>");
            builder.AppendLine("// Generated by AI/UI/Generate Screen Registry. Do not modify manually.");
            builder.AppendLine("// </auto-generated>");
            builder.AppendLine("using AI.Framework.UI;");
            builder.AppendLine("using AI.UI;");
            builder.AppendLine();
            string generatedNamespace = Environment.GetEnvironmentVariable("AI_UI_SCREEN_REGISTRY_NAMESPACE");
            if (string.IsNullOrWhiteSpace(generatedNamespace))
            {
                generatedNamespace = DefaultGeneratedNamespace;
            }

            builder.AppendLine($"namespace {generatedNamespace}");
            builder.AppendLine("{");
            builder.AppendLine("    public static class UIScreenRegistryGenerated");
            builder.AppendLine("    {");
            builder.AppendLine("        public static void Register(UIScreenRuntime runtime)");
            builder.AppendLine("        {");
            builder.AppendLine("            if (runtime == null)");
            builder.AppendLine("            {");
            builder.AppendLine("                return;");
            builder.AppendLine("            }");
            builder.AppendLine();

            for (int i = 0; i < entries.Count; i++)
            {
                Entry entry = entries[i];
                builder.AppendLine("            runtime.Register(new UIScreenDescriptor(");
                builder.AppendLine($"                typeof({entry.ScreenType.FullName}),");
                builder.AppendLine($"                typeof({entry.PanelType.FullName}),");
                builder.AppendLine($"                \"{Escape(entry.Attribute.AssetKey)}\",");
                builder.AppendLine($"                UILayerId.{entry.Attribute.Layer},");
                builder.AppendLine($"                UICacheMode.{entry.Attribute.CacheMode},");
                builder.AppendLine($"                UIScreenMode.{entry.Attribute.ScreenMode},");
                builder.AppendLine($"                {entry.Attribute.AllowMultiple.ToString().ToLowerInvariant()},");
                builder.AppendLine($"                {entry.Attribute.DefaultSortingOrder},");
                builder.AppendLine($"                {BuildTags(entry.Attribute.Tags)}));");
            }

            builder.AppendLine("        }");
            builder.AppendLine("    }");
            builder.AppendLine("}");
            File.WriteAllText(GeneratedPath, builder.ToString(), Encoding.UTF8);
        }

        private static string Escape(string value)
        {
            return value.Replace("\\\\", "\\\\\\\\").Replace("\"", "\\\"");
        }

        private static string BuildTags(string tags)
        {
            if (string.IsNullOrWhiteSpace(tags))
            {
                return "System.Array.Empty<string>()";
            }

            string[] values = tags.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(value => value.Trim())
                .Where(value => value.Length > 0)
                .Select(value => $"\"{Escape(value)}\"")
                .ToArray();

            return values.Length == 0 ? "System.Array.Empty<string>()" : $"new[] {{ {string.Join(", ", values)} }}";
        }

        private readonly struct Entry
        {
            public Entry(Type screenType, Type panelType, UIScreenAttribute attribute)
            {
                ScreenType = screenType;
                PanelType = panelType;
                Attribute = attribute;
            }

            public Type ScreenType { get; }

            public Type PanelType { get; }

            public UIScreenAttribute Attribute { get; }
        }
    }
}
