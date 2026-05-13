using System.Collections.Concurrent;
using CovidDashboard.Api.Models;

namespace CovidDashboard.Api.Services;

// ─── Interface ────────────────────────────────────────────────────────────────

public interface IOutbreakDataStore
{
    IReadOnlyList<OutbreakRegion> GetAllRegions();
    OutbreakRegion? GetRegionById(string regionId);
    IReadOnlyList<OutbreakRegion> GetRegionsByState(string stateName);
    void UpsertRegion(OutbreakRegion region);

    DashboardStats GetStats();
    void SetStats(DashboardStats stats);

    void AddAlert(AlertNotification alert);
    IReadOnlyList<AlertNotification> GetAlerts(int limit);
}

// ─── Implementation ───────────────────────────────────────────────────────────

public class OutbreakDataStore : IOutbreakDataStore
{
    private readonly ConcurrentDictionary<string, OutbreakRegion> _regions = new();

    private volatile DashboardStats _stats = new()
    {
        TotalIndiaCases      = 0,
        TotalActiveOutbreaks = 0,
        NewCasesLast5Min     = 0,
        MostInfectedRegion   = "-",
        DangerLevel          = "LOW",
        LastUpdated          = DateTime.UtcNow.ToString("o")
    };

    // Rolling list — newest first; protected by a lock (simple enough here)
    private readonly LinkedList<AlertNotification> _alerts = new();
    private readonly object _alertLock = new();
    private const int MaxAlerts = 50;

    // ── Regions ──────────────────────────────────────────────────────────────

    public IReadOnlyList<OutbreakRegion> GetAllRegions() =>
        _regions.Values.ToList();

    public OutbreakRegion? GetRegionById(string regionId) =>
        _regions.TryGetValue(regionId, out var r) ? r : null;

    public IReadOnlyList<OutbreakRegion> GetRegionsByState(string stateName) =>
        _regions.Values
                .Where(r => r.ParentRegion.Equals(stateName, StringComparison.OrdinalIgnoreCase))
                .ToList();

    public void UpsertRegion(OutbreakRegion region) =>
        _regions[region.RegionId] = region;

    // ── Stats ────────────────────────────────────────────────────────────────

    public DashboardStats GetStats() => _stats;

    public void SetStats(DashboardStats stats) => _stats = stats;

    // ── Alerts ───────────────────────────────────────────────────────────────

    public void AddAlert(AlertNotification alert)
    {
        lock (_alertLock)
        {
            _alerts.AddFirst(alert);
            while (_alerts.Count > MaxAlerts)
                _alerts.RemoveLast();
        }
    }

    public IReadOnlyList<AlertNotification> GetAlerts(int limit)
    {
        lock (_alertLock)
        {
            return _alerts.Take(Math.Min(limit, MaxAlerts)).ToList();
        }
    }
}
