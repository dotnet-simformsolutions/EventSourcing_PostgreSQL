namespace EventSourcingApiDemo.Domain
{
    public record AccountOpened(Guid AccountId, string OwnerName, decimal InitialBalance) : IEvent;
    public record MoneyDeposited(Guid AccountId, decimal Amount) : IEvent;
    public record MoneyWithdrawn(Guid AccountId, decimal Amount) : IEvent;
}
