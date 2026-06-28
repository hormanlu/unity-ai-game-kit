using System;
using System.Collections.Generic;

namespace AI.Core.Subsystem
{
    public sealed class AISubsystemMessageBus
    {
        private readonly Dictionary<Type, List<Delegate>> m_handlers = new Dictionary<Type, List<Delegate>>();

        public IDisposable Subscribe<T>(Action<T> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Type messageType = typeof(T);
            if (!m_handlers.TryGetValue(messageType, out List<Delegate> handlers))
            {
                handlers = new List<Delegate>();
                m_handlers.Add(messageType, handlers);
            }

            handlers.Add(handler);
            return new Subscription(this, messageType, handler);
        }

        public void Publish<T>(T message)
        {
            if (!m_handlers.TryGetValue(typeof(T), out List<Delegate> handlers) || handlers.Count == 0)
            {
                return;
            }

            Delegate[] snapshot = handlers.ToArray();
            for (int index = 0; index < snapshot.Length; index++)
            {
                if (snapshot[index] is Action<T> action)
                {
                    action(message);
                }
            }
        }

        public void Clear()
        {
            m_handlers.Clear();
        }

        private void Unsubscribe(Type messageType, Delegate handler)
        {
            if (!m_handlers.TryGetValue(messageType, out List<Delegate> handlers))
            {
                return;
            }

            handlers.Remove(handler);
            if (handlers.Count == 0)
            {
                m_handlers.Remove(messageType);
            }
        }

        private sealed class Subscription : IDisposable
        {
            private readonly AISubsystemMessageBus m_bus;
            private readonly Type m_messageType;
            private Delegate m_handler;

            public Subscription(AISubsystemMessageBus bus, Type messageType, Delegate handler)
            {
                m_bus = bus;
                m_messageType = messageType;
                m_handler = handler;
            }

            public void Dispose()
            {
                if (m_handler == null)
                {
                    return;
                }

                m_bus.Unsubscribe(m_messageType, m_handler);
                m_handler = null;
            }
        }
    }
}
