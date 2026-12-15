using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using F1Telemetry.API.Hubs;
using F1Telemetry.Application.DTOs;
using F1Telemetry.Domain.Entities;
using F1Telemetry.Infrastructure.Data;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Distributed;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace F1Telemetry.API.Services;

public class LapTimeConsumerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<LapTimeConsumerService> _logger;
    private readonly IHubContext<F1TelemetryHub> _hubContext;
    private readonly IDistributedCache _cache;
    private readonly IConfiguration _configuration;

    private IConnection? _connection;
    private IModel? _channel;
    private const string QueueName = "f1_laptimes_queue";

    // Caches em memória: thread-safe e extremamente rápidos (guardam metadados do piloto para evitar queries repetidas)
    private readonly ConcurrentDictionary<int, DriverDto> _knownDrivers = new();
    private readonly ConcurrentDictionary<int, bool> _knownSessions = new();

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public LapTimeConsumerService(
        IServiceProvider serviceProvider,
        ILogger<LapTimeConsumerService> logger,
        IHubContext<F1TelemetryHub> hubContext,
        IDistributedCache cache,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _hubContext = hubContext;
        _cache = cache;
        _configuration = configuration;
    }

    private void InitRabbitMQ()
    {
        var hostName = _configuration["RabbitMQ:HostName"] ?? "localhost";
        var factory = new ConnectionFactory
        {
            HostName = hostName,
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.QueueDeclare(queue: QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            InitRabbitMQ();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Não foi possível conectar ao RabbitMQ ao iniciar o LapTimeConsumerService.");
            return;
        }

        var consumer = new AsyncEventingBasicConsumer(_channel!);

        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);

            try
            {
                var lapData = JsonSerializer.Deserialize<LapTime>(message);
                if (lapData == null)
                {
                    _logger.LogWarning("Mensagem vazia ou nula recebida da fila {QueueName}. Descartando.", QueueName);
                    _channel!.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
                    return;
                }

                lapData.Id = Guid.NewGuid();

                using var scope = _serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<F1TelemetryDbContext>();

                // 1. Verificação de Piloto (mantendo metadados em cache para enriquecer o broadcast SignalR)
                if (!_knownDrivers.TryGetValue(lapData.DriverNumber, out var driverDto))
                {
                    await _semaphore.WaitAsync(stoppingToken);
                    try
                    {
                        if (!_knownDrivers.TryGetValue(lapData.DriverNumber, out driverDto))
                        {
                            var driver = await dbContext.Drivers.FindAsync(new object[] { lapData.DriverNumber }, stoppingToken);
                            if (driver == null)
                            {
                                var incomingDriver = lapData.Driver;
                                driver = new Driver
                                {
                                    DriverNumber = lapData.DriverNumber,
                                    FullName = !string.IsNullOrWhiteSpace(incomingDriver?.FullName)
                                        ? incomingDriver.FullName
                                        : "Piloto " + lapData.DriverNumber,
                                    TeamName = !string.IsNullOrWhiteSpace(incomingDriver?.TeamName)
                                        ? incomingDriver.TeamName
                                        : "Equipe Simulada",
                                    NameAcronym = incomingDriver?.NameAcronym,
                                    TeamColor = incomingDriver?.TeamColor
                                };
                                dbContext.Drivers.Add(driver);
                                await dbContext.SaveChangesAsync(stoppingToken);
                            }

                            driverDto = driver.ToDto();
                            _knownDrivers.TryAdd(lapData.DriverNumber, driverDto);
                        }
                    }
                    finally
                    {
                        _semaphore.Release();
                    }
                }

                // Evita que EF tente reinserir a entidade Driver vinda no payload JSON
                lapData.Driver = null!;

                // 2. Verificação de Sessão (garantindo a hierarquia Season -> GrandPrix -> Session)
                if (!_knownSessions.ContainsKey(lapData.SessionKey))
                {
                    await _semaphore.WaitAsync(stoppingToken);
                    try
                    {
                        if (!_knownSessions.ContainsKey(lapData.SessionKey))
                        {
                            var session = await dbContext.Sessions.FindAsync(new object[] { lapData.SessionKey }, stoppingToken);
                            if (session == null)
                            {
                                const int defaultMeetingKey = 1;
                                int defaultSeasonYear = DateTime.UtcNow.Year;

                                var season = await dbContext.Seasons.FindAsync(new object[] { defaultSeasonYear }, stoppingToken);
                                if (season == null)
                                {
                                    dbContext.Seasons.Add(new Season { Year = defaultSeasonYear });
                                    await dbContext.SaveChangesAsync(stoppingToken);
                                }

                                var grandPrix = await dbContext.GrandPrixes.FindAsync(new object[] { defaultMeetingKey }, stoppingToken);
                                if (grandPrix == null)
                                {
                                    dbContext.GrandPrixes.Add(new GrandPrix
                                    {
                                        MeetingKey = defaultMeetingKey,
                                        SeasonYear = defaultSeasonYear,
                                        RoundNumber = 0,
                                        CountryName = "Simulation",
                                        CircuitShortName = "Simulated Circuit"
                                    });
                                    await dbContext.SaveChangesAsync(stoppingToken);
                                }

                                dbContext.Sessions.Add(new Session
                                {
                                    SessionKey = lapData.SessionKey,
                                    MeetingKey = defaultMeetingKey,
                                    SessionName = "Simulação",
                                    DateStart = DateTime.UtcNow
                                });
                                await dbContext.SaveChangesAsync(stoppingToken);
                            }
                            _knownSessions.TryAdd(lapData.SessionKey, true);
                        }
                    }
                    finally
                    {
                        _semaphore.Release();
                    }
                }

                // 3. Inserção da volta
                dbContext.LapTimes.Add(lapData);
                await dbContext.SaveChangesAsync(stoppingToken);

                // 4. Invalida cache da sessão no Redis para evitar dados obsoletos
                try
                {
                    await _cache.RemoveAsync($"laptimes_session_{lapData.SessionKey}", stoppingToken);
                }
                catch (Exception cacheEx)
                {
                    _logger.LogWarning(cacheEx, "Falha ao invalidar cache Redis para a sessão {SessionKey}.", lapData.SessionKey);
                }

                // 5. Envia DTO enriquecido com dados do piloto (sem ciclos de referência) via SignalR
                var lapDto = lapData.ToDto() with { Driver = driverDto };
                await _hubContext.Clients.All.SendAsync("ReceiveNewLap", lapDto, stoppingToken);
                await _hubContext.Clients
                    .Group(F1TelemetryHub.GetSessionGroup(lapData.SessionKey))
                    .SendAsync("ReceiveSessionLap", lapDto, stoppingToken);

                _channel!.BasicAck(ea.DeliveryTag, multiple: false);

                _logger.LogInformation("✅ Volta {Lap} do Piloto {Driver} processada e transmitida ao vivo!", lapData.LapNumber, lapData.DriverNumber);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "❌ Mensagem JSON inválida na fila {QueueName}. Descartando mensagem.", QueueName);
                _channel!.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erro ao processar mensagem da fila {QueueName}. Redelivered={Redelivered}", QueueName, ea.Redelivered);
                _channel!.BasicNack(ea.DeliveryTag, multiple: false, requeue: !ea.Redelivered);
            }
        };

        _channel!.BasicConsume(queue: QueueName, autoAck: false, consumer: consumer);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Encerramento normal do serviço
        }
    }

    public override void Dispose()
    {
        if (_channel?.IsOpen == true) _channel.Close();
        _channel?.Dispose();

        if (_connection?.IsOpen == true) _connection.Close();
        _connection?.Dispose();

        _semaphore.Dispose();
        base.Dispose();
    }
}
