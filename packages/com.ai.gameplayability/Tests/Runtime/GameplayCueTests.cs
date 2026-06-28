using NUnit.Framework;

namespace AI.GameplayAbility.Tests
{
    public class GameplayCueTests
    {
        [Test]
        public void RecordingCueSink_collects_entries()
        {
            RecordingCueSink sink = new RecordingCueSink();
            AbilitySystem caster = new AbilitySystem(1);
            AbilitySystem target = new AbilitySystem(2);

            sink.OnCue(new CueId(10), caster, target);
            sink.OnCue(new CueId(11), caster, null);

            Assert.AreEqual(2, sink.Entries.Count);
            Assert.AreEqual(10, sink.Entries[0].CueId.Id);
            Assert.AreEqual(1, sink.Entries[0].SourceUnitId);
            Assert.AreEqual(2, sink.Entries[0].TargetUnitId);
            Assert.IsNull(sink.Entries[1].TargetUnitId);
        }

        [Test]
        public void NullCueSink_is_noop()
        {
            // 仅确保不抛异常
            NullCueSink.Instance.OnCue(new CueId(1), null, null);
            Assert.Pass();
        }

        [Test]
        public void NullCueSink_default_BeginCue_returns_already_ended_handle()
        {
            ICueHandle handle = NullCueSink.Instance.BeginCue(new CueId(99), null, null);
            Assert.IsNotNull(handle);
            Assert.IsFalse(handle.IsActive, "默认 sink 不支持持续 Cue，返回已结束句柄");
            handle.Cancel(); // 幂等，不应抛
        }

        [Test]
        public void RecordingCueSink_BeginCue_returns_active_handle_then_End_marks_inactive()
        {
            RecordingCueSink sink = new RecordingCueSink();
            AbilitySystem caster = new AbilitySystem(1);
            AbilitySystem target = new AbilitySystem(2);

            ICueHandle h = sink.BeginCue(new CueId(50), caster, target);
            Assert.IsTrue(h.IsActive);
            Assert.AreEqual(1, sink.Entries.Count);
            Assert.AreEqual(RecordingCueSink.EntryKind.Begin, sink.Entries[0].Kind);

            sink.EndCue(h);
            Assert.IsFalse(h.IsActive);
            Assert.AreEqual(2, sink.Entries.Count);
            Assert.AreEqual(RecordingCueSink.EntryKind.End, sink.Entries[1].Kind);
            Assert.AreEqual(sink.Entries[0].HandleId, sink.Entries[1].HandleId);
        }

        [Test]
        public void RecordingCueSink_handle_Cancel_records_cancel_entry_and_is_idempotent()
        {
            RecordingCueSink sink = new RecordingCueSink();
            AbilitySystem caster = new AbilitySystem(1);

            ICueHandle h = sink.BeginCue(new CueId(50), caster, null);
            h.Cancel();
            Assert.IsFalse(h.IsActive);
            Assert.AreEqual(2, sink.Entries.Count);
            Assert.AreEqual(RecordingCueSink.EntryKind.Cancel, sink.Entries[1].Kind);

            // 幂等：再次 Cancel / End 都不应再写入新 entry
            h.Cancel();
            sink.EndCue(h);
            Assert.AreEqual(2, sink.Entries.Count);
        }

        [Test]
        public void RecordingCueSink_multiple_handles_have_distinct_ids()
        {
            RecordingCueSink sink = new RecordingCueSink();
            AbilitySystem caster = new AbilitySystem(1);

            ICueHandle h1 = sink.BeginCue(new CueId(50), caster, null);
            ICueHandle h2 = sink.BeginCue(new CueId(50), caster, null);
            ICueHandle h3 = sink.BeginCue(new CueId(51), caster, null);

            // 三条 Begin entry，HandleId 1/2/3 递增
            Assert.AreEqual(1, sink.Entries[0].HandleId);
            Assert.AreEqual(2, sink.Entries[1].HandleId);
            Assert.AreEqual(3, sink.Entries[2].HandleId);

            // Cancel h2 不应影响 h1 / h3
            h2.Cancel();
            Assert.IsTrue(h1.IsActive);
            Assert.IsFalse(h2.IsActive);
            Assert.IsTrue(h3.IsActive);
        }
    }
}
