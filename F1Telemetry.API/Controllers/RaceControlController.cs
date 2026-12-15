using F1Telemetry.Application.DTOs;
using F1Telemetry.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace F1Telemetry.API.Controllers;

[ApiController]
[Route("api/v1/sessions/{sessionKey}/racecontrol")]
public class RaceControlController : ControllerBase
{
    private readonly IRaceControlRepository _repository;

    public RaceControlController(IRaceControlRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<IActionResult> GetRaceControlEvents(int sessionKey)
    {
        var events = (await _repository.GetEventsBySessionAsync(sessionKey))
            .Select(e => e.ToDto())
            .ToList();

        return Ok(events);
    }
}
