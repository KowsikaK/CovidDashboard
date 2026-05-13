using Microsoft.AspNetCore.SignalR;
using CovidDashboard.Api.Hubs;
using CovidDashboard.Api.Models;
using CovidDashboard.Api.Services;

namespace CovidDashboard.Api.Services;

/// <summary>
/// Drives the real-time simulation:
///   Every 2 s  → RegionUpdate   (round-robin, one region per tick)
///   Every 6 s  → TransmissionEvent  (tick % 3 == 0)
///   Every 10 s → StatsUpdate        (tick % 5 == 0)
///   Every 30 s → Alert              (tick % 15 == 0, only if CRITICAL/EXTREME exists)
/// </summary>
public class OutbreakSimulationService : BackgroundService
{
    private readonly IOutbreakDataStore _store;
    private readonly IHubContext<OutbreakHub> _hub;
    private readonly ILogger<OutbreakSimulationService> _logger;
    private readonly Random _rng = new();

    // Severity thresholds (totalCases)
    private static readonly (long Max, string Label)[] SeverityThresholds =
    {
        (50_000,  "LOW"),
        (100_000, "MODERATE"),
        (150_000, "HIGH"),
        (200_000, "CRITICAL"),
        (long.MaxValue, "EXTREME"),
    };

    // New-cases ranges per severity (min, max)
    private static readonly Dictionary<string, (int Min, int Max)> CaseRanges = new()
    {
        ["LOW"]      = (10,  150),
        ["MODERATE"] = (50,  400),
        ["HIGH"]     = (200, 800),
        ["CRITICAL"] = (500, 1500),
        ["EXTREME"]  = (800, 2000),
    };

    public OutbreakSimulationService(
        IOutbreakDataStore store,
        IHubContext<OutbreakHub> hub,
        ILogger<OutbreakSimulationService> logger)
    {
        _store  = store;
        _hub    = hub;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Simulation service started");

        var regions     = _store.GetAllRegions().ToList();
        var regionCount = regions.Count;
        long tick       = 0;
        int  index      = 0;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            tick++;

            // ── 1. RegionUpdate — one region, round-robin ──────────────────
            var region = GetUpdatedRegion(regions[index % regionCount]);
            _store.UpsertRegion(region);
            await _hub.Clients.All.SendAsync("RegionUpdate", region, stoppingToken);
            index++;

            // ── 2. TransmissionEvent — every 3rd tick ─────────────────────
            if (tick % 3 == 0)
            {
                var tx = BuildTransmissionEvent();
                if (tx is not null)
                    await _hub.Clients.All.SendAsync("TransmissionEvent", tx, stoppingToken);
            }

            // ── 3. StatsUpdate — every 5th tick ───────────────────────────
            if (tick % 5 == 0)
            {
                var stats = ComputeStats();
                _store.SetStats(stats);
                await _hub.Clients.All.SendAsync("StatsUpdate", stats, stoppingToken);
            }

            // ── 4. Alert — every 15th tick ────────────────────────────────
            if (tick % 15 == 0)
            {
                var alert = BuildAlert();
                if (alert is not null)
                {
                    _store.AddAlert(alert);
                    await _hub.Clients.All.SendAsync("Alert", alert, stoppingToken);
                }
            }

            // Refresh local snapshot every full cycle so new totals feed
            // the stats / transmission logic
            if (index % regionCount == 0)
                regions = _store.GetAllRegions().ToList();
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private OutbreakRegion GetUpdatedRegion(OutbreakRegion current)
    {
        // Clone so we don't mutate the store's reference before upsert
        var r = Clone(current);

        var (minNew, maxNew) = CaseRanges[r.Severity];
        var newCases = _rng.Next(minNew, maxNew + 1);

        r.PreviousNewCases  = r.NewCasesLast5Min;
        r.NewCasesLast5Min  = newCases;
        r.TotalCases       += newCases;
        r.ActiveCases       = Math.Max(0, (r.ActiveCases ?? 0) + _rng.Next(-50, newCases / 2 + 1));
        r.RecoveredCases    = (r.RecoveredCases ?? 0) + _rng.Next(0, 80);
        r.Timestamp         = DateTime.UtcNow.ToString("o");

        r.Severity    = ComputeSeverity(r.TotalCases);
        r.SafeToGoOut = r.Severity is "LOW" or "MODERATE";

        r.TrendDirection = newCases > r.PreviousNewCases * 1.15 ? "RISING"
                         : newCases < r.PreviousNewCases * 0.85 ? "FALLING"
                         : "STABLE";

        return r;
    }

    private TransmissionEvent? BuildTransmissionEvent()
    {
        var all = _store.GetAllRegions().ToList();
        if (all.Count < 2) return null;

        // Prefer high-severity sources
        var candidates = all.Where(r => r.Severity is "HIGH" or "CRITICAL" or "EXTREME").ToList();
        if (candidates.Count == 0) candidates = all;

        var src = candidates[_rng.Next(candidates.Count)];
        OutbreakRegion tgt;
        do { tgt = all[_rng.Next(all.Count)]; }
        while (tgt.RegionId == src.RegionId);

        var severityWeight = src.Severity switch
        {
            "EXTREME"  => 0.8,
            "CRITICAL" => 0.65,
            "HIGH"     => 0.50,
            "MODERATE" => 0.35,
            _          => 0.20,
        };
        var intensity = Math.Clamp(severityWeight + (_rng.NextDouble() * 0.3 - 0.15), 0.0, 1.0);

        return new TransmissionEvent
        {
            Id                 = $"tx-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            SourceRegionId     = src.RegionId,
            SourceRegionName   = src.RegionName,
            SourceCoordinates  = src.Coordinates,
            TargetRegionId     = tgt.RegionId,
            TargetRegionName   = tgt.RegionName,
            TargetCoordinates  = tgt.Coordinates,
            Timestamp          = DateTime.UtcNow.ToString("o"),
            Intensity          = Math.Round(intensity, 3),
        };
    }

    private DashboardStats ComputeStats()
    {
        var all    = _store.GetAllRegions().ToList();
        var top    = all.MaxBy(r => r.TotalCases);
        var total  = all.Sum(r => r.TotalCases);
        var newSum = all.Sum(r => r.NewCasesLast5Min);
        var active = all.Count(r => r.Severity != "LOW");

        return new DashboardStats
        {
            TotalIndiaCases      = total,
            TotalActiveOutbreaks = active,
            NewCasesLast5Min     = newSum,
            MostInfectedRegion   = top?.RegionName ?? "-",
            DangerLevel          = top?.Severity ?? "LOW",
            LastUpdated          = DateTime.UtcNow.ToString("o"),
        };
    }

    private AlertNotification? BuildAlert()
    {
        var critical = _store.GetAllRegions()
                             .Where(r => r.Severity is "CRITICAL" or "EXTREME")
                             .ToList();
        if (critical.Count == 0) return null;

        var region = critical[_rng.Next(critical.Count)];
        return new AlertNotification
        {
            Id         = $"alert-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            RegionName = region.RegionName,
            Message    = $"CRITICAL SURGE: {region.RegionName} reports {region.NewCasesLast5Min:N0} new cases in the last 5 minutes",
            Severity   = region.Severity,
            Timestamp  = DateTime.UtcNow.ToString("o"),
        };
    }

    private static string ComputeSeverity(long totalCases)
    {
        foreach (var (max, label) in SeverityThresholds)
            if (totalCases < max) return label;
        return "EXTREME";
    }

    private static OutbreakRegion Clone(OutbreakRegion r) => new()
    {
        RegionId           = r.RegionId,
        RegionName         = r.RegionName,
        ParentRegion       = r.ParentRegion,
        TotalCases         = r.TotalCases,
        NewCasesLast5Min   = r.NewCasesLast5Min,
        PreviousNewCases   = r.PreviousNewCases,
        Severity           = r.Severity,
        SafeToGoOut        = r.SafeToGoOut,
        Coordinates        = new Coordinates { Lat = r.Coordinates.Lat, Lng = r.Coordinates.Lng },
        TransmissionSource = r.TransmissionSource,
        Timestamp          = r.Timestamp,
        ActiveCases        = r.ActiveCases,
        RecoveredCases     = r.RecoveredCases,
        DeathCount         = r.DeathCount,
        TrendDirection     = r.TrendDirection,
    };
}
