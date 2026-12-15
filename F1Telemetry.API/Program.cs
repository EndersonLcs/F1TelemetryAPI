using F1Telemetry.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using F1Telemetry.Application.Interfaces;
using F1Telemetry.Domain.Interfaces;
using F1Telemetry.Infrastructure.External;
using F1Telemetry.Infrastructure.Repositories;
using F1Telemetry.Infrastructure.Services;
using F1Telemetry.API.Services;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Configuração do Banco de Dados PostgreSQL
builder.Services.AddDbContext<F1TelemetryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configuração do Redis
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("RedisConnection");
    options.InstanceName = "F1Telemetry_"; // Prefixo para as chaves
});

builder.Services.AddScoped<ILapTimeRepository, LapTimeRepository>();
builder.Services.AddScoped<IHistoricalRepository, HistoricalRepository>();
builder.Services.AddScoped<IPitStopRepository, PitStopRepository>();
builder.Services.AddScoped<IRaceControlRepository, RaceControlRepository>();
builder.Services.AddScoped<IOpenF1SyncService, OpenF1SyncService>();

var openF1BaseUrl = builder.Configuration["OpenF1:BaseUrl"] ?? "https://api.openf1.org/v1/";
builder.Services.AddHttpClient<IOpenF1Client, OpenF1Client>(client =>
{
    client.BaseAddress = new Uri(openF1BaseUrl.EndsWith('/') ? openF1BaseUrl : openF1BaseUrl + "/");
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("F1TelemetryPitWall/1.0");
});

// Adiciona os controllers e Swagger
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddSignalR();

// Configuração do CORS usando origens explícitas do appsettings.json
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:4200", "http://127.0.0.1:4200" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // Obrigatório para conexões SignalR/WebSockets
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Registra o Worker que ficará lendo a fila em segundo plano
builder.Services.AddHostedService<LapTimeConsumerService>();

var app = builder.Build();

app.UseCors("CorsPolicy");
// Configura o pipeline HTTP.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();
// Mapeia a rota do WebSocket
app.MapHub<F1Telemetry.API.Hubs.F1TelemetryHub>("/hubs/telemetry");

app.Run();

// Expõe a classe Program para o projeto de testes de integração
public partial class Program { }
