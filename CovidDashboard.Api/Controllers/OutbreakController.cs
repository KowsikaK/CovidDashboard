using Microsoft.AspNetCore.Mvc;
using CovidDashboard.Api.Models;
using CovidDashboard.Api.Services;

namespace CovidDashboard.Api.Controllers;

[ApiController]
[Route("api")]
[Produces("application/json")]
public class OutbreakController : ControllerBase
{
    private readonly IOutbreakDataStore _store;
    private readonly ILogger<OutbreakController> _logger;

    public OutbreakController(IOutbreakDataStore store, ILogger<OutbreakController> logger)
    {
        _store  = store;
        _logger = logger;
    }

  [HttpGet("hello")]
  public async Task<IActionResult> hello()
  {
    return Ok("hello");
  }

    // ── GET /api/regions ──────────────────────────────────────────────────────
    /// <summary>Returns a snapshot of all 20 city regions.</summary>
    [HttpGet("regions")]
    [ProducesResponseType(typeof(IReadOnlyList<OutbreakRegion>), StatusCodes.Status200OK)]
    public IActionResult GetAllRegions()
    {
        var regions = _store.GetAllRegions();
        _logger.LogDebug("GetAllRegions → {Count} regions", regions.Count);
        return Ok(regions);
    }

    // ── GET /api/regions/{regionId} ───────────────────────────────────────────
    /// <summary>Returns a single region by its ID (e.g. MH-MUMBAI), or 404.</summary>
    [HttpGet("regions/{regionId}")]
    [ProducesResponseType(typeof(OutbreakRegion), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetRegionById(string regionId)
    {
        var region = _store.GetRegionById(regionId);
        if (region is null)
        {
            _logger.LogWarning("GetRegionById: regionId '{RegionId}' not found", regionId);
            return NotFound(new { message = $"Region '{regionId}' not found." });
        }
        return Ok(region);
    }

    // ── GET /api/regions/by-state/{stateName} ─────────────────────────────────
    /// <summary>Returns all regions whose parentRegion matches stateName (case-insensitive).</summary>
    [HttpGet("regions/by-state/{stateName}")]
    [ProducesResponseType(typeof(IReadOnlyList<OutbreakRegion>), StatusCodes.Status200OK)]
    public IActionResult GetRegionsByState(string stateName)
    {
        var regions = _store.GetRegionsByState(stateName);
        _logger.LogDebug("GetRegionsByState '{State}' → {Count} regions", stateName, regions.Count);
        return Ok(regions);
    }

    // ── GET /api/stats ────────────────────────────────────────────────────────
    /// <summary>Returns the latest computed DashboardStats snapshot.</summary>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(DashboardStats), StatusCodes.Status200OK)]
    public IActionResult GetStats()
    {
        return Ok(_store.GetStats());
    }

    // ── GET /api/alerts?limit=20 ──────────────────────────────────────────────
    /// <summary>Returns recent AlertNotifications, newest first. Max 50.</summary>
    [HttpGet("alerts")]
    [ProducesResponseType(typeof(IReadOnlyList<AlertNotification>), StatusCodes.Status200OK)]
    public IActionResult GetAlerts([FromQuery] int limit = 20)
    {
        var clamped = Math.Clamp(limit, 1, 50);
        return Ok(_store.GetAlerts(clamped));
    }
}
