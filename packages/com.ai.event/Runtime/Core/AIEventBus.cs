using System;
using System.Collections.Generic;

namespace AI.Event
{
    public sealed class AIEventBus : IAIEventBus
    {
        private static int s_nextBusId;

        private readonly int m_busId;
        private readonly Dictionary<int, IAIEventTypeStorage> m_subscriptions = new Dictionary<int, IAIEventTypeStorage>();
        private readonly List<IAIEventTypeStorage> m_activeStorages = new List<IAIEventTypeStorage>();
        private int m_nextSubscriptionId;

        public AIEventBus()
        {
            m_busId = ++s_nextBusId;
        }

        public AIEventSubscription Subscribe<TEvent>(AIEventHandler<TEvent> handler)
            where TEvent : struct
        {
            return Subscribe(handler, null);
        }

        public AIEventSubscription Subscribe<TEvent>(AIEventHandler<TEvent> handler, string ownerName)
            where TEvent : struct
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            int subscriptionId = ++m_nextSubscriptionId;
            AIEventTypeStorage<TEvent>.Subscribe(m_busId, subscriptionId, handler, ownerName);
            RegisterStorage(AIEventTypeStorage<TEvent>.Instance, subscriptionId);
            return new AIEventSubscription(this, subscriptionId);
        }

        public void Publish<TEvent>(in TEvent eventData)
            where TEvent : struct
        {
            AIEventTypeStorage<TEvent>.Publish(m_busId, in eventData);
        }

        public void PublishQueued<TEvent>(in TEvent eventData, int delayFrames = 0)
            where TEvent : struct
        {
            AIEventTypeStorage<TEvent>.Queue(m_busId, in eventData, delayFrames < 0 ? 0 : delayFrames);
            RegisterStorage(AIEventTypeStorage<TEvent>.Instance, 0);
        }

        public void FlushQueued()
        {
            for (int index = 0; index < m_activeStorages.Count; index++)
            {
                m_activeStorages[index].FlushQueued(m_busId);
            }
        }

        public void Clear()
        {
            for (int index = 0; index < m_activeStorages.Count; index++)
            {
                m_activeStorages[index].Clear(m_busId);
            }

            m_activeStorages.Clear();
            m_subscriptions.Clear();
        }

        public AIEventBusDebugSnapshot GetDebugSnapshot()
        {
            var entries = new List<AIEventBusDebugEntry>(m_activeStorages.Count);
            int queuedEventCount = 0;
            for (int index = 0; index < m_activeStorages.Count; index++)
            {
                IAIEventTypeStorage storage = m_activeStorages[index];
                AIEventBusDebugEntry entry = storage.CreateDebugEntry(m_busId);
                entries.Add(entry);
                queuedEventCount += entry.QueuedCount;
            }

            return new AIEventBusDebugSnapshot(entries.ToArray(), queuedEventCount);
        }

        internal void Unsubscribe(int subscriptionId)
        {
            if (!m_subscriptions.TryGetValue(subscriptionId, out IAIEventTypeStorage storage))
            {
                return;
            }

            storage.Unsubscribe(m_busId, subscriptionId);
            m_subscriptions.Remove(subscriptionId);
        }

        private void RegisterStorage(IAIEventTypeStorage storage, int subscriptionId)
        {
            if (subscriptionId > 0)
            {
                m_subscriptions[subscriptionId] = storage;
            }

            for (int index = 0; index < m_activeStorages.Count; index++)
            {
                if (ReferenceEquals(m_activeStorages[index], storage))
                {
                    return;
                }
            }

            m_activeStorages.Add(storage);
        }
    }
}
