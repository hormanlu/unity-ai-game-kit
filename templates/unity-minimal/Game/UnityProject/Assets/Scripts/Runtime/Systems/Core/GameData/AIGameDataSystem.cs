using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AI.Core.Subsystem;
using UnityEngine;
using UnityEngine.Scripting;

namespace AI.Runtime
{
    [Preserve]
    [AISubsystemDependency(typeof(AILogSystem))]
    [AISubsystemDependency(typeof(AISettingsSystem))]
    [AISubsystem(priority: -65, phase: AISubsystemPhase.Runtime)]
    public sealed class AIGameDataSystem : AIGameInstanceSubsystem
    {
        private readonly Dictionary<string, byte[]> m_tables = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        private AIGameDataSettings m_settings;

        public bool IsLoaded { get; private set; }

        public string LastLoadedDataRoot { get; private set; }

        public IReadOnlyDictionary<string, byte[]> Tables => m_tables;

        protected override void OnInitialize()
        {
            m_settings = GetSubsystem<AISettingsSystem>()?.GameDataSettings ?? new AIGameDataSettings();
        }

        protected override void OnStart()
        {
            if (m_settings.LoadOnStart)
            {
                LoadAsync().GetAwaiter().GetResult();
            }
        }

        public async Task LoadAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string dataRoot = ResolveDataRoot();
            LastLoadedDataRoot = dataRoot;
            m_tables.Clear();

            if (!Directory.Exists(dataRoot))
            {
                AILogSystem.Current?.Warning($"GameData root does not exist: {dataRoot}");
                IsLoaded = true;
                await Task.CompletedTask;
                return;
            }

            string[] files = Directory.GetFiles(dataRoot, "*.bytes", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string file = files[i];
                string tableId = Path.GetFileNameWithoutExtension(file);
                m_tables[tableId] = File.ReadAllBytes(file);
            }

            IsLoaded = true;
            AILogSystem.Current?.Info($"Loaded {m_tables.Count} GameData table byte file(s) from {dataRoot}.");
            await Task.CompletedTask;
        }

        public bool TryGetTableBytes(string tableId, out byte[] bytes)
        {
            if (string.IsNullOrWhiteSpace(tableId))
            {
                bytes = null;
                return false;
            }

            return m_tables.TryGetValue(tableId, out bytes);
        }

        public byte[] GetRequiredTableBytes(string tableId)
        {
            if (TryGetTableBytes(tableId, out byte[] bytes))
            {
                return bytes;
            }

            throw new KeyNotFoundException($"GameData table '{tableId}' was not loaded.");
        }

        private string ResolveDataRoot()
        {
            string relativePath = m_settings != null && !string.IsNullOrWhiteSpace(m_settings.StreamingAssetsRelativePath)
                ? m_settings.StreamingAssetsRelativePath.Trim().Trim('/', '\\')
                : "GameData";
            return Path.Combine(Application.streamingAssetsPath, relativePath);
        }
    }
}
