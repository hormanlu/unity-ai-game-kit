using NUnit.Framework;

namespace AI.Event.Tests
{
    public sealed class AIEventBusTests
    {
        [Test]
        public void Publish_DispatchesToSubscriber()
        {
            var bus = new AIEventBus();
            int receivedValue = 0;

            bus.Subscribe<TestEvent>(OnEvent);
            var eventData = new TestEvent(42);
            bus.Publish(in eventData);

            Assert.AreEqual(42, receivedValue);

            void OnEvent(in TestEvent data)
            {
                receivedValue = data.Value;
            }
        }

        [Test]
        public void Dispose_RemovesSubscriber()
        {
            var bus = new AIEventBus();
            int callCount = 0;
            AIEventSubscription subscription = bus.Subscribe<TestEvent>(OnEvent);

            subscription.Dispose();
            var eventData = new TestEvent(1);
            bus.Publish(in eventData);

            Assert.AreEqual(0, callCount);

            void OnEvent(in TestEvent data)
            {
                callCount++;
            }
        }

        [Test]
        public void FlushQueued_DispatchesDelayedEvent()
        {
            var bus = new AIEventBus();
            int callCount = 0;
            bus.Subscribe<TestEvent>(OnEvent);
            var eventData = new TestEvent(1);

            bus.PublishQueued(in eventData, 1);
            bus.FlushQueued();
            Assert.AreEqual(0, callCount);

            bus.FlushQueued();
            Assert.AreEqual(1, callCount);

            void OnEvent(in TestEvent data)
            {
                callCount++;
            }
        }

        private readonly struct TestEvent
        {
            public TestEvent(int value)
            {
                Value = value;
            }

            public int Value { get; }
        }
    }
}
