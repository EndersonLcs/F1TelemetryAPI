using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace F1Telemetry.IngestionWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly ConnectionFactory _factory;
    private const string QueueName = "f1_laptimes_queue";
    private const int DefaultSessionKey = 9158;

    private sealed record SimulatedDriver(
        int Number,
        string FullName,
        string TeamName,
        string NameAcronym,
        string TeamColor,
        int BasePaceMs,
        string Compound);

    private static readonly SimulatedDriver[] SimulatedGrid =
    {
        new(1, "Max Verstappen", "Red Bull Racing", "VER", "3671C6", 71300, "SOFT"),
        new(4, "Lando Norris", "McLaren", "NOR", "FF8000", 71420, "SOFT"),
        new(16, "Charles Leclerc", "Ferrari", "LEC", "E80020", 71500, "MEDIUM"),
        new(81, "Oscar Piastri", "McLaren", "PIA", "FF8000", 71580, "SOFT"),
        new(44, "Lewis Hamilton", "Mercedes", "HAM", "27F4D2", 71650, "MEDIUM"),
        new(63, "George Russell", "Mercedes", "RUS", "27F4D2", 71720, "MEDIUM"),
        new(55, "Carlos Sainz", "Ferrari", "SAI", "E80020", 71780, "HARD"),
        new(14, "Fernando Alonso", "Aston Martin", "ALO", "229971", 72050, "MEDIUM"),
        new(11, "Sergio Perez", "Red Bull Racing", "PER", "3671C6", 72120, "HARD"),
        new(22, "Yuki Tsunoda", "RB", "TSU", "6692FF", 72350, "SOFT")
    };

    public Worker(ILogger<Worker> logger, IConfiguration configuration)
    {
        _logger = logger;
        var hostName = configuration["RabbitMQ:HostName"] ?? "localhost";
        _factory = new ConnectionFactory { HostName = hostName };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var connection = _factory.CreateConnection();
        using var channel = connection.CreateModel();

        channel.QueueDeclare(queue: QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

        _logger.LogInformation("Worker de Ingestão iniciado (grid simulado com {Count} pilotos). Conectado ao RabbitMQ.", SimulatedGrid.Length);

        var lapByDriver = SimulatedGrid.ToDictionary(d => d.Number, _ => 1);
        int driverIndex = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var driver = SimulatedGrid[driverIndex];
            int currentLap = lapByDriver[driver.Number];

            // Degradação leve por volta + variação aleatória realista de pista
            int tireDegradationMs = currentLap * 35;
            int lapDurationMs = driver.BasePaceMs + tireDegradationMs + Random.Shared.Next(-350, 650);

            var newLap = new
            {
                SessionKey = DefaultSessionKey,
                DriverNumber = driver.Number,
                LapNumber = currentLap,
                LapDurationMs = (double)lapDurationMs,
                TireCompound = driver.Compound,
                TireAge = currentLap,
                Driver = new
                {
                    DriverNumber = driver.Number,
                    driver.FullName,
                    driver.TeamName,
                    driver.NameAcronym,
                    driver.TeamColor
                },
                Timestamp = DateTime.UtcNow
            };

            string message = JsonSerializer.Serialize(newLap);
            var body = Encoding.UTF8.GetBytes(message);

            channel.BasicPublish(exchange: "", routingKey: QueueName, basicProperties: null, body: body);

            _logger.LogInformation(
                "Volta {Lap} de {Driver} (#{Number}) enviada para a fila! Tempo: {Time}ms ({Compound})",
                newLap.LapNumber, driver.FullName, driver.Number, newLap.LapDurationMs, newLap.TireCompound);

            lapByDriver[driver.Number] = currentLap + 1;
            driverIndex = (driverIndex + 1) % SimulatedGrid.Length;

            // Publica uma volta a cada 1.5s para dar dinamismo ao Live Timing multi-piloto
            await Task.Delay(1500, stoppingToken);
        }
    }
}
