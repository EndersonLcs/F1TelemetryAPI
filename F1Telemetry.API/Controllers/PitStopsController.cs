using F1Telemetry.Application.DTOs;
using F1Telemetry.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace F1Telemetry.API.Controllers;

[ApiController]
[Route("api/v1/sessions/{sessionKey}/pitstops")]
public class PitStopsController : ControllerBase
{
    private readonly IPitStopRepository _repository;

    public PitStopsController(IPitStopRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<IActionResult> GetPitStops(int sessionKey)
    {
        var pitStops = (await _repository.GetPitStopsBySessionAsync(sessionKey))
            .Select(p => p.ToDto())
            .ToList();

        return Ok(pitStops);
    }
}
