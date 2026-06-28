using System;
using System.Collections.Generic;

namespace AI.Event
{
    internal interface IAIEventTypeStorage
    {
        void Unsubscribe(int busId, int subscriptionId);

        void FlushQueued(int busId);

        void Clear(int busId);

        AIEventBusDebugEntry CreateDebugEntry(int busId);
    }

    internal sealed class AIEventTypeStorage<TEvent> : IAIEventTypeStorage
        where TEvent : struct
    {
        private static readonly AIEventTypeStorage<TEvent> s_instance = new AIEventTypeStorage<TEvent>();

        private readonly Dictionary<int, EventState> m_states = new Dictionary<int, EventState>();

        public static AIEventTypeStorage<TEvent> Instance => s_instance;

        public static void Subscribe(int busId, int subscriptionId, AIEventHandler<TEvent> handler, string ownerName)
        {
            EventState state = s_instance.GetOrCreateState(busId);
            state.Add(subscriptionId, handler, ownerName);
        }

        public static void Publish(int busId, in TEvent eventData)
        {
            if (!s_instance.m_states.TryGetValue(busId, out EventState state))
            {
                return;
            }

            state.Publish(in eventData);
        }

        public static void Queue(int busId, in TEvent eventData, int delayFrames)
        {
            EventState state = s_instance.GetOrCreateState(busId);
            state.Queue(in eventData, delayFrames);
        }

        public void Unsubscribe(int busId, int subscriptionId)
        {
            if (m_states.TryGetValue(busId, out EventState state))
            {
                state.Remove(subscriptionId);
            }
        }

        public void FlushQueued(int busId)
        {
            if (m_states.TryGetValue(busId, out EventState state))
            {
                state.FlushQueued();
            }
        }

        public void Clear(int busId)
        {
            if (m_states.TryGetValue(busId, out EventState state))
            {
                state.Clear();
                m_states.Remove(busId);
            }
        }

        public AIEventBusDebugEntry CreateDebugEntry(int busId)
        {
            if (!m_states.TryGetValue(busId, out EventState state))
            {
                return new AIEventBusDebugEntry(typeof(TEvent).FullName, 0, 0, 0, Array.Empty<string>());
            }

            return state.CreateDebugEntry(typeof(TEvent).FullName);
        }

        private EventState GetOrCreateState(int busId)
        {
            if (!m_states.TryGetValue(busId, out EventState state))
            {
                state = new EventState();
                m_states.Add(busId, state);
            }

            return state;
        }

        private sealed class EventState
        {
            private readonly List<Subscriber> m_subscribers = new List<Subscriber>();
            private readonly List<QueuedEvent> m_queue = new List<QueuedEvent>();
            private int m_dispatchDepth;
            private bool m_needsCompact;
            private long m_publishCount;

            public void Add(int subscriptionId, AIEventHandler<TEvent> handler, string ownerName)
            {
                m_subscribers.Add(new Subscriber(subscriptionId, handler, ownerName));
            }

            public void Remove(int subscriptionId)
            {
                for (int index = 0; index < m_subscribers.Count; index++)
                {
                    Subscriber subscriber = m_subscribers[index];
                    if (subscriber.SubscriptionId != subscriptionId || !subscriber.IsActive)
                    {
                        continue;
                    }

                    subscriber.IsActive = false;
                    m_subscribers[index] = subscriber;
                    m_needsCompact = true;
                    break;
                }

                if (m_dispatchDepth == 0 && m_needsCompact)
                {
                    CompactInactiveSubscribers();
                }
            }

            public void Publish(in TEvent eventData)
            {
                m_publishCount++;
                m_dispatchDepth++;
                try
                {
                    for (int index = 0; index < m_subscribers.Count; index++)
                    {
                        Subscriber subscriber = m_subscribers[index];
                        if (subscriber.IsActive)
                        {
                            subscriber.Handler(in eventData);
                        }
                    }
                }
                finally
                {
                    m_dispatchDepth--;
                    if (m_dispatchDepth == 0 && m_needsCompact)
                    {
                        CompactInactiveSubscribers();
                    }
                }
            }

            public void Queue(in TEvent eventData, int delayFrames)
            {
                m_queue.Add(new QueuedEvent(eventData, delayFrames));
            }

            public void FlushQueued()
            {
                for (int index = m_queue.Count - 1; index >= 0; index--)
                {
                    QueuedEvent queuedEvent = m_queue[index];
                    if (queuedEvent.DelayFrames > 0)
                    {
                        queuedEvent.DelayFrames--;
                        m_queue[index] = queuedEvent;
                        continue;
                    }

                    Publish(in queuedEvent.EventData);
                    m_queue.RemoveAt(index);
                }
            }

            public void Clear()
            {
                m_subscribers.Clear();
                m_queue.Clear();
                m_needsCompact = false;
                m_dispatchDepth = 0;
                m_publishCount = 0;
            }

            public AIEventBusDebugEntry CreateDebugEntry(string eventTypeName)
            {
                int activeCount = 0;
                for (int index = 0; index < m_subscribers.Count; index++)
                {
                    if (m_subscribers[index].IsActive)
                    {
                        activeCount++;
                    }
                }

                string[] owners = new string[activeCount];
                int ownerIndex = 0;
                for (int index = 0; index < m_subscribers.Count; index++)
                {
                    Subscriber subscriber = m_subscribers[index];
                    if (!subscriber.IsActive)
                    {
                        continue;
                    }

                    owners[ownerIndex++] = subscriber.OwnerName;
                }

                return new AIEventBusDebugEntry(eventTypeName, activeCount, m_queue.Count, m_publishCount, owners);
            }

            private void CompactInactiveSubscribers()
            {
                for (int index = m_subscribers.Count - 1; index >= 0; index--)
                {
                    if (!m_subscribers[index].IsActive)
                    {
                        m_subscribers.RemoveAt(index);
                    }
                }

                m_needsCompact = false;
            }
        }

        private struct Subscriber
        {
            public Subscriber(int subscriptionId, AIEventHandler<TEvent> handler, string ownerName)
            {
                SubscriptionId = subscriptionId;
                Handler = handler;
                OwnerName = string.IsNullOrEmpty(ownerName) ? "Unknown" : ownerName;
                IsActive = true;
            }

            public int SubscriptionId;

            public AIEventHandler<TEvent> Handler;

            public string OwnerName;

            public bool IsActive;
        }

        private struct QueuedEvent
        {
            public QueuedEvent(in TEvent eventData, int delayFrames)
            {
                EventData = eventData;
                DelayFrames = delayFrames;
            }

            public TEvent EventData;

            public int DelayFrames;
        }
    }
}
