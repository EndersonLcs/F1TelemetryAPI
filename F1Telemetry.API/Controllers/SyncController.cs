using F1Telemetry.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

namespace F1Telemetry.API.Controllers;

[ApiController]
[Route("api/v1/sync")]
public class SyncController : ControllerBase
{
    private readonly IOpenF1SyncService _syncService;
    private readonly IDistributedCache _cache;
    private readonly ILogger<SyncController> _logger;

    public SyncController(
        IOpenF1SyncService syncService,
        IDistributedCache cache,
        ILogger<SyncController> logger)
    {
        _syncService = syncService;
        _cache = cache;
        _logger = logger;
    }

    // Sincroniza uma temporada real da OpenF1 (GPs + Sessões)
    [HttpPost("seasons/{year:int}")]
    public async Task<IActionResult> SyncSeason(int year, CancellationToken ct)
    {
        int maxYear = DateTime.UtcNow.Year + 1;
        if (year < 2023 || year > maxYear)
        {
            return BadRequest(new
            {
                message = $"A OpenF1 API cobre temporadas a partir de 2023 até {maxYear}."
            });
        }

        try
        {
            var result = await _syncService.SyncSeasonAsync(year, ct);
            return Ok(result);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro ao comunicar com a OpenF1 API ao sincronizar temporada {Year}.", year);
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                message = "Falha ao consultar a OpenF1 API. Tente novamente em instantes."
            });
        }
    }

    // Sincroniza pilotos, voltas (com pneus/stints), pit stops e direção de prova de uma sessão real
    [HttpPost("sessions/{sessionKey:int}")]
    public async Task<IActionResult> SyncSessionTelemetry(int sessionKey, CancellationToken ct)
    {
        try
        {
            var result = await _syncService.SyncSessionTelemetryAsync(sessionKey, ct);
            if (result == null)
            {
                return NotFound(new
                {
                    message = $"Sessão {sessionKey} não encontrada no banco. Sincronize a temporada correspondente primeiro."
                });
            }

            // Invalida o cache Redis de voltas dessa sessão
            try
            {
                await _cache.RemoveAsync($"laptimes_session_{sessionKey}", ct);
            }
            catch (Exception cacheEx)
            {
                _logger.LogWarning(cacheEx, "Falha ao invalidar cache Redis após sincronizar sessão {SessionKey}.", sessionKey);
            }

            return Ok(result);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro ao comunicar com a OpenF1 API ao sincronizar sessão {SessionKey}.", sessionKey);
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                message = "Falha ao consultar a OpenF1 API. Tente novamente em instantes."
            });
        }
    }
}
