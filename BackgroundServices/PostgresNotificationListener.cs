using Npgsql;
using System.Text.Json;

namespace EventSourcingApiDemo.BackgroundServices
{
    public class PostgresNotificationListener : BackgroundService
    {
        private readonly string _connectionString;

        public PostgresNotificationListener(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("Default")!;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync(stoppingToken);

            conn.Notification += (sender, e) =>
            {
                var payload = JsonSerializer.Deserialize<EventNotification>(e.Payload);
                Console.WriteLine($" Received event: {payload.streamType} on stream {payload.streamId}");
                // You can trigger read model updates, send SignalR messages, etc.
            };

            await using (var cmd = new NpgsqlCommand("LISTEN event_channel;", conn))
            {
                await cmd.ExecuteNonQueryAsync(stoppingToken);
            }

            Console.WriteLine("🔊 Listening for PostgreSQL notifications...");

            while (!stoppingToken.IsCancellationRequested)
            {
                await conn.WaitAsync(stoppingToken); // blocks until a NOTIFY is received
            }
        }

        private record EventNotification(string streamId, string streamType);
    }
}
