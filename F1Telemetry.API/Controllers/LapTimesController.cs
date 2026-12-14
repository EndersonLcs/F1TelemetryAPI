using System.Text.Json;
using F1Telemetry.Application.DTOs;
using F1Telemetry.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

namespace F1Telemetry.API.Controllers;

[ApiController]
[Route("api/v1/sessions/{sessionKey}/laptimes")]
public class LapTimesController : ControllerBase
{
    private readonly ILapTimeRepository _repository;
    private readonly IDistributedCache _cache;
    private readonly ILogger<LapTimesController> _logger;

    public LapTimesController(
        ILapTimeRepository repository,
        IDistributedCache cache,
        ILogger<LapTimesController> logger)
    {
        _repository = repository;
        _cache = cache;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetLapTimes(int sessionKey)
    {
        string cacheKey = $"laptimes_session_{sessionKey}";

        // 1. Tenta buscar do Redis (com fallback seguro caso o cache esteja indisponível)
        try
        {
            var cachedData = await _cache.GetStringAsync(cacheKey);

            if (!string.IsNullOrEmpty(cachedData))
            {
                var lapsFromCache = JsonSerializer.Deserialize<IEnumerable<LapTimeDto>>(cachedData);
                if (lapsFromCache is not null)
                    return Ok(lapsFromCache);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao ler cache Redis para a chave {CacheKey}. Seguindo para o banco de dados.", cacheKey);
        }

        // 2. Cache MISS: Busca no banco de dados e mapeia para DTO (sem ciclos de referência)
        var laps = (await _repository.GetLapTimesBySessionAsync(sessionKey))
            .Select(l => l.ToDto())
            .ToList();

        if (laps.Count == 0) return NotFound();

        // 3. Salva no Redis com expiração (5 minutos)
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        };

        try
        {
            await _cache.SetStringAsync(
                cacheKey,
                JsonSerializer.Serialize(laps),
                cacheOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao gravar cache Redis para a chave {CacheKey}.", cacheKey);
        }

        return Ok(laps);
    }

    [HttpGet("fastest")]
    public async Task<IActionResult> GetFastestLap(int sessionKey)
    {
        var fastestLap = await _repository.GetFastestLapBySessionAsync(sessionKey);

        if (fastestLap == null)
            return NotFound(new { message = "Nenhuma volta encontrada para esta sessão." });

        return Ok(fastestLap.ToDto());
    }
}
