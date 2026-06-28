namespace AI.Event
{
    public interface IAIEventBus
    {
        AIEventSubscription Subscribe<TEvent>(AIEventHandler<TEvent> handler)
            where TEvent : struct;

        AIEventSubscription Subscribe<TEvent>(AIEventHandler<TEvent> handler, string ownerName)
            where TEvent : struct;

        void Publish<TEvent>(in TEvent eventData)
            where TEvent : struct;

        void PublishQueued<TEvent>(in TEvent eventData, int delayFrames = 0)
            where TEvent : struct;

        void FlushQueued();

        void Clear();

        AIEventBusDebugSnapshot GetDebugSnapshot();
    }
}
