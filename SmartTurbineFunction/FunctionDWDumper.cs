using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace SmartTurbineFunction
{
    public class FunctionDWDumper
    {
        private readonly ILogger<FunctionDWDumper> _logger;

        public FunctionDWDumper(ILogger<FunctionDWDumper> logger)
        {
            _logger = logger;
        }

        [Function("FunctionDWDumper")]
        public async Task Run(
            [EventHubTrigger(
                "turbine-telemetry",
                Connection = "EventHubConnection",
                IsBatched = false)] string eventData)
        {
            _logger.LogInformation($"Event received: {eventData}");

            var telemetry = JsonSerializer.Deserialize<TelemetryPayload>(
                eventData,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            string status =
                (telemetry!.WindSpeed > 15 &&
                telemetry.GeneratedPower < 5)
                ? "URGENT"
                : "HEALTHY";

            string connectionString =
                Environment.GetEnvironmentVariable("AzureWebJobsStorage")!;

            var tableClient =
                new TableClient(connectionString, "TurbineMetrics");

            await tableClient.CreateIfNotExistsAsync();

            var entity = new TableEntity(
                telemetry.DeviceId!,
                Guid.NewGuid().ToString())
            {
                { "TimestampValue", telemetry.Timestamp! },
                { "WindSpeed", telemetry.WindSpeed },
                { "GeneratedPower", telemetry.GeneratedPower },
                { "TurbineSpeed", telemetry.TurbineSpeed },
                { "Status", status }
            };

            await tableClient.AddEntityAsync(entity);

            _logger.LogInformation(
                $"Saved DeviceId={telemetry.DeviceId}, Status={status}");
        }
    }
}