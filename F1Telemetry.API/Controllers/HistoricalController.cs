using F1Telemetry.Application.DTOs;
using F1Telemetry.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace F1Telemetry.API.Controllers;

[ApiController]
[Route("api/v1/historical")]
public class HistoricalController : ControllerBase
{
    private readonly IHistoricalRepository _repository;
    private readonly IHostEnvironment _environment;

    public HistoricalController(IHistoricalRepository repository, IHostEnvironment environment)
    {
        _repository = repository;
        _environment = environment;
    }

    // RF03: Arquivo de Temporadas e seus GPs
    [HttpGet("seasons")]
    public async Task<IActionResult> GetSeasons()
    {
        var seasons = (await _repository.GetSeasonsWithGrandPrixesAsync())
            .Select(s => s.ToDto())
            .ToList();

        return Ok(seasons);
    }

    // RF02: Histórico do Fim de Semana (Sessões de um GP)
    [HttpGet("grandprix/{meetingKey}/sessions")]
    public async Task<IActionResult> GetSessionsByGrandPrix(int meetingKey)
    {
        var sessions = (await _repository.GetSessionsByGrandPrixAsync(meetingKey))
            .Select(s => s.ToDto())
            .ToList();

        if (sessions.Count == 0)
            return NotFound(new { message = $"Nenhuma sessão encontrada para o MeetingKey {meetingKey}." });

        return Ok(sessions);
    }

    // Rota utilitária de desenvolvimento/QA para popular o banco e permitir os testes do Worker
    [HttpPost("seed")]
    public async Task<IActionResult> SeedTestData()
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        var seeded = await _repository.SeedInitialDataAsync();
        if (!seeded)
            return BadRequest(new { message = "O banco de dados já possui dados iniciais." });

        return Ok(new { message = "Ambiente de QA populado! Temporada 2024, GP Brasil, Sessão 9158 e Piloto 44 criados." });
    }
}
