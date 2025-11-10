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

        public async Task SaveAsync(string streamType, Guid streamId, int expectedVersion, IEnumerable<IEvent> events, string? createdBy = null)
        {
            using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            using var tx = await conn.BeginTransactionAsync();

            var currentVersion = await conn.ExecuteScalarAsync<int?>(@"
            select max(version) from events where stream_type=@st and stream_id=@sid
        ", new { st = streamType, sid = streamId }, tx);

            if ((currentVersion ?? 0) != expectedVersion)
                throw new InvalidOperationException("Concurrency conflict");

            var version = expectedVersion;
            var insertedCount = 0;
            foreach (var e in events)
            {
                version++;
                insertedCount++;
                var data = JsonSerializer.Serialize(e, e.GetType(), _jsonOptions);
                await conn.ExecuteAsync(@"
                insert into events(id, stream_type, stream_id, version, type, data, created_at, created_by)
                values (@id, @st, @sid, @ver, @type, @data::jsonb, @createdAt, @createdBy)
            ", new
                {
                    id = Guid.NewGuid(),
                    st = streamType,
                    sid = streamId,
                    ver = version,
                    type = e.GetType().Name,
                    data,
                    createdAt = DateTime.UtcNow,
                    createdBy = createdBy ?? "system"
                }, tx);
            }
            if (insertedCount > 0)
            {
                var payload = JsonSerializer.Serialize(new
                {
                    StreamType = streamType,
                    StreamId = streamId,
                    EventsCount = insertedCount
                }, _jsonOptions);

                var safePayload = payload.Replace("'", "''");
                var sql = $"NOTIFY event_channel, '{safePayload}';";
                await conn.ExecuteAsync(sql, transaction: tx);
            }
            await tx.CommitAsync();
        }

        public async Task<IReadOnlyList<IEvent>> LoadAsync(string streamType, Guid streamId, DateTime? asOf = null)
        {
            using var conn = new NpgsqlConnection(_connString);
            var query = @"select type, data::text from events where stream_type=@st and stream_id=@sid";
            if (asOf.HasValue)
                query += " and created_at <= @asOf";
            query += " order by version";

            var rows = await conn.QueryAsync<(string type, string data)>(query, new { st = streamType, sid = streamId, asOf });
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
