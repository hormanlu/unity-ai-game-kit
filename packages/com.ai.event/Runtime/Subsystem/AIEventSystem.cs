using AI.Core.Subsystem;
using AI.Event.Definitions;
using UnityEngine.Scripting;

namespace AI.Event.Subsystem
{
    [Preserve]
    [AISubsystem(priority: -90, phase: AISubsystemPhase.Core)]
    public sealed class AIEventSystem : AIGameInstanceSubsystem
    {
        private readonly AIEventBus m_bus = new AIEventBus();

        public override AITickMode TickMode => AITickMode.Update;

        public IAIEventBus Bus => m_bus;

        public AIEventSubscription Subscribe<TEvent>(AIEventHandler<TEvent> handler)
            where TEvent : struct
        {
            return m_bus.Subscribe(handler, SubsystemName);
        }

        public AIEventSubscription Subscribe<TEvent>(AIEventHandler<TEvent> handler, string ownerName)
            where TEvent : struct
        {
            return m_bus.Subscribe(handler, ownerName);
        }

        public void Publish<TEvent>(in TEvent eventData)
            where TEvent : struct
        {
            m_bus.Publish(in eventData);
        }

        public void PublishQueued<TEvent>(in TEvent eventData, int delayFrames = 0)
            where TEvent : struct
        {
            m_bus.PublishQueued(in eventData, delayFrames);
        }

        public AIEventBusDebugSnapshot GetDebugSnapshot()
        {
            return m_bus.GetDebugSnapshot();
        }

        protected override void OnInitialize()
        {
            var eventData = new AIEventSystemInitializedEvent(SubsystemName);
            Publish(in eventData);
        }

        protected override void OnUpdate(float deltaTime)
        {
            m_bus.FlushQueued();
        }

        protected override void OnShutdown()
        {
            var eventData = new AIEventSystemShutdownEvent(SubsystemName);
            Publish(in eventData);
            m_bus.Clear();
        }
    }
}
