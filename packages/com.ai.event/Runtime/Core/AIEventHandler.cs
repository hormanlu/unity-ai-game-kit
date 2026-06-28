namespace AI.Event
{
    public delegate void AIEventHandler<TEvent>(in TEvent eventData)
        where TEvent : struct;
}
