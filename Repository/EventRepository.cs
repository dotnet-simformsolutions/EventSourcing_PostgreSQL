using Dapper;
using EventSourcingApiDemo.Domain;
using Npgsql;
using System.Text.Json;

namespace EventSourcingApiDemo.Repository
{
    public class EventRepository
    {
        private readonly string _connString;
        private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        public EventRepository(IConfiguration config)
        {
            _connString = config.GetConnectionString("Default")!;
        }

        public async Task SaveAsync(string streamType, Guid streamId, int expectedVersion, IEnumerable<IEvent> events)
        {
            using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            using var tx = conn.BeginTransaction();

            var currentVersion = await conn.ExecuteScalarAsync<int?>(@"
            select max(version) from events where stream_type=@st and stream_id=@sid
        ", new { st = streamType, sid = streamId }, tx);

            if ((currentVersion ?? 0) != expectedVersion)
                throw new InvalidOperationException("Concurrency conflict");

            var version = expectedVersion;
            foreach (var e in events)
            {
                version++;
                var data = JsonSerializer.Serialize(e, e.GetType(), _jsonOptions);
                await conn.ExecuteAsync(@"
                insert into events(id, stream_type, stream_id, version, type, data)
                values (@id, @st, @sid, @ver, @type, @data::jsonb)
            ", new
                {
                    id = Guid.NewGuid(),
                    st = streamType,
                    sid = streamId,
                    ver = version,
                    type = e.GetType().Name,
                    data
                }, tx);
            }

            await tx.CommitAsync();
        }

        public async Task<IReadOnlyList<IEvent>> LoadAsync(string streamType, Guid streamId)
        {
            using var conn = new NpgsqlConnection(_connString);
            var rows = await conn.QueryAsync<(string type, string data)>(@"
            select type, data::text from events where stream_type=@st and stream_id=@sid order by version
        ", new { st = streamType, sid = streamId });

            return rows.Select(r => Deserialize(r.type, r.data)).ToList();
        }

        private IEvent Deserialize(string type, string json) =>
            type switch
            {
                nameof(AccountOpened) => JsonSerializer.Deserialize<AccountOpened>(json, _jsonOptions)!,
                nameof(MoneyDeposited) => JsonSerializer.Deserialize<MoneyDeposited>(json, _jsonOptions)!,
                nameof(MoneyWithdrawn) => JsonSerializer.Deserialize<MoneyWithdrawn>(json, _jsonOptions)!,
                _ => throw new InvalidOperationException($"Unknown event type {type}")
            };
    }
}
