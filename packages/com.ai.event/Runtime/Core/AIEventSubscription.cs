using System;

namespace AI.Event
{
    public sealed class AIEventSubscription : IDisposable
    {
        private readonly AIEventBus m_bus;
        private readonly int m_subscriptionId;
        private bool m_isDisposed;

        internal AIEventSubscription(AIEventBus bus, int subscriptionId)
        {
            m_bus = bus ?? throw new ArgumentNullException(nameof(bus));
            m_subscriptionId = subscriptionId;
        }

        public bool IsDisposed => m_isDisposed;

        public void Dispose()
        {
            if (m_isDisposed)
            {
                return;
            }

            m_isDisposed = true;
            m_bus.Unsubscribe(m_subscriptionId);
        }
    }
}
