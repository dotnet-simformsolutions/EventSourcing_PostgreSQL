namespace EventSourcingApiDemo.Domain
{
    public interface IAggregate
    {
        Guid Id { get; }
        int Version { get; }
        IReadOnlyList<IEvent> DequeueUncommittedEvents();
    }

}
