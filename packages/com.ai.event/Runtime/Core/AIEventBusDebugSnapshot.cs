using System;

namespace AI.Event
{
    public sealed class AIEventBusDebugSnapshot
    {
        public AIEventBusDebugSnapshot(AIEventBusDebugEntry[] entries, int queuedEventCount)
        {
            Entries = entries ?? Array.Empty<AIEventBusDebugEntry>();
            QueuedEventCount = queuedEventCount;
        }

        public AIEventBusDebugEntry[] Entries { get; }

        public int QueuedEventCount { get; }
    }

    public readonly struct AIEventBusDebugEntry
    {
        public AIEventBusDebugEntry(
            string eventTypeName,
            int subscriberCount,
            int queuedCount,
            long publishCount,
            string[] subscriberOwners)
        {
            EventTypeName = eventTypeName;
            SubscriberCount = subscriberCount;
            QueuedCount = queuedCount;
            PublishCount = publishCount;
            SubscriberOwners = subscriberOwners ?? Array.Empty<string>();
        }

        public string EventTypeName { get; }

        public int SubscriberCount { get; }

        public int QueuedCount { get; }

        public long PublishCount { get; }

        public string[] SubscriberOwners { get; }
    }
}
