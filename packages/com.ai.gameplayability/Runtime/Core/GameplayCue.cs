using System;

namespace AI.GameplayAbility
{
    /// <summary>
    /// 持续型 Cue 的句柄。由 IGameplayCueSink.BeginCue 返回，
    /// 调用方持有它来 Cancel / 查询 IsActive。
    ///
    /// 即发即弃 Cue（OnCue）不返回 Handle，保持零开销。
    /// </summary>
    public interface ICueHandle
    {
        /// <summary>句柄是否仍处于活跃状态（未被 End / Cancel）。</summary>
        bool IsActive { get; }

        /// <summary>
        /// 主动取消该 Cue。表现层应停止动画 / 残留特效；幂等。
        /// </summary>
        void Cancel();
    }

    /// <summary>
    /// GameplayCue 表现层订阅器。Battle Core 不直接依赖渲染。
    /// 在 batchmode/headless 场景使用 NullCueSink 或 RecordingCueSink（写入 BattleReplay）。
    ///
    /// 接口分两种语义：
    ///   - OnCue(...)：即发即弃 Cue（命中闪光、伤害飘字），调用方不需要句柄。
    ///   - BeginCue(...) / EndCue(...)：持续型 Cue（链锁缠绕、出血 DoT 标记），返回 ICueHandle。
    /// 所有 Sink 必须实现 OnCue；Begin/End 默认实现为 no-op，新 Sink 选择性覆写。
    /// </summary>
    public interface IGameplayCueSink
    {
        void OnCue(CueId id, AbilitySystem source, AbilitySystem target);

        /// <summary>
        /// 开启一个持续 Cue。返回 ICueHandle 用于 Cancel / 查询。
        /// 默认实现：无视，返回 NullCueHandle.Instance（已结束）。
        /// </summary>
        ICueHandle BeginCue(CueId id, AbilitySystem source, AbilitySystem target)
        {
            return NullCueHandle.Instance;
        }

        /// <summary>
        /// 显式结束某 Cue（与 Cancel 区别：End 是"自然结束"，Cancel 是"被打断"）。
        /// 默认实现：无视。
        /// </summary>
        void EndCue(ICueHandle handle) { }
    }

    /// <summary>
    /// 已结束的句柄占位。用于不支持持续 Cue 的 Sink 直接返回，避免 null。
    /// </summary>
    public sealed class NullCueHandle : ICueHandle
    {
        public static readonly NullCueHandle Instance = new NullCueHandle();
        public bool IsActive => false;
        public void Cancel() { }
    }

    public sealed class NullCueSink : IGameplayCueSink
    {
        public static readonly NullCueSink Instance = new NullCueSink();
        public void OnCue(CueId id, AbilitySystem source, AbilitySystem target) { }

        public ICueHandle BeginCue(CueId id, AbilitySystem source, AbilitySystem target)
        {
            return NullCueHandle.Instance;
        }

        public void EndCue(ICueHandle handle) { }
    }

    /// <summary>
    /// 用于跑测/重放：把 Cue 广播事件记录下来，不真正播放。
    /// 也支持 BeginCue / EndCue 持续型，记录开/关两条事件。
    /// </summary>
    public sealed class RecordingCueSink : IGameplayCueSink
    {
        public enum EntryKind
        {
            Instant = 0,
            Begin = 1,
            End = 2,
            Cancel = 3,
        }

        public sealed class Entry
        {
            public CueId CueId;
            public int? SourceUnitId;
            public int? TargetUnitId;
            public EntryKind Kind;
            public int HandleId; // Begin 分配的递增 id；Instant=0
        }

        private sealed class RecordingHandle : ICueHandle
        {
            private readonly RecordingCueSink m_owner;
            public int HandleId;
            public CueId CueId;
            public int? SourceUnitId;
            public int? TargetUnitId;
            public bool IsActive { get; private set; } = true;

            public RecordingHandle(RecordingCueSink owner) { m_owner = owner; }

            public void Cancel()
            {
                if (!IsActive) return;
                IsActive = false;
                m_owner.m_entries.Add(new Entry
                {
                    CueId = CueId,
                    SourceUnitId = SourceUnitId,
                    TargetUnitId = TargetUnitId,
                    Kind = EntryKind.Cancel,
                    HandleId = HandleId,
                });
            }

            internal void MarkEnded()
            {
                IsActive = false;
            }
        }

        private readonly System.Collections.Generic.List<Entry> m_entries = new System.Collections.Generic.List<Entry>();
        private int m_nextHandleId = 1;

        public System.Collections.Generic.IReadOnlyList<Entry> Entries => m_entries;

        public void OnCue(CueId id, AbilitySystem source, AbilitySystem target)
        {
            m_entries.Add(new Entry
            {
                CueId = id,
                SourceUnitId = source?.OwnerId,
                TargetUnitId = target?.OwnerId,
                Kind = EntryKind.Instant,
                HandleId = 0,
            });
        }

        public ICueHandle BeginCue(CueId id, AbilitySystem source, AbilitySystem target)
        {
            int handleId = m_nextHandleId++;
            RecordingHandle handle = new RecordingHandle(this)
            {
                HandleId = handleId,
                CueId = id,
                SourceUnitId = source?.OwnerId,
                TargetUnitId = target?.OwnerId,
            };
            m_entries.Add(new Entry
            {
                CueId = id,
                SourceUnitId = source?.OwnerId,
                TargetUnitId = target?.OwnerId,
                Kind = EntryKind.Begin,
                HandleId = handleId,
            });
            return handle;
        }

        public void EndCue(ICueHandle handle)
        {
            if (!(handle is RecordingHandle rh) || !rh.IsActive) return;
            rh.MarkEnded();
            m_entries.Add(new Entry
            {
                CueId = rh.CueId,
                SourceUnitId = rh.SourceUnitId,
                TargetUnitId = rh.TargetUnitId,
                Kind = EntryKind.End,
                HandleId = rh.HandleId,
            });
        }

        public void Clear()
        {
            m_entries.Clear();
            m_nextHandleId = 1;
        }
    }
}
