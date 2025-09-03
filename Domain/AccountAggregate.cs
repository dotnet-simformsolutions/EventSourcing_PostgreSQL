namespace EventSourcingApiDemo.Domain
{
    public class AccountAggregate : IAggregate
    {
        private readonly List<IEvent> _uncommitted = new();

        public Guid Id { get; private set; }
        public string OwnerName { get; private set; } = string.Empty;
        public decimal Balance { get; private set; }
        public int Version { get; private set; }

        public static AccountAggregate Create(Guid id, string owner, decimal initialBalance)
        {
            var agg = new AccountAggregate();
            agg.Apply(new AccountOpened(id, owner, initialBalance), true);
            return agg;
        }

        public void Deposit(decimal amount) =>
            Apply(new MoneyDeposited(Id, amount), true);

        public void Withdraw(decimal amount)
        {
            if (Balance < amount)
                throw new InvalidOperationException("Insufficient funds");

            Apply(new MoneyWithdrawn(Id, amount), true);
        }

        public void Rehydrate(IEnumerable<IEvent> events)
        {
            foreach (var e in events) Apply(e, false);
            _uncommitted.Clear();
        }

        private void Apply(IEvent e, bool isNew)
        {
            switch (e)
            {
                case AccountOpened(var id, var owner, var initial):
                    Id = id; OwnerName = owner; Balance = initial; break;
                case MoneyDeposited(_, var amt):
                    Balance += amt; break;
                case MoneyWithdrawn(_, var amt):
                    Balance -= amt; break;
            }

            Version++;
            if (isNew) _uncommitted.Add(e);
        }

        public IReadOnlyList<IEvent> DequeueUncommittedEvents()
        {
            var copy = _uncommitted.ToArray();
            _uncommitted.Clear();
            return copy;
        }
    }
}
