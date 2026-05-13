using System.Text.Json.Serialization;

namespace CovidDashboard.Api.Models;

public class Coordinates
{
    [JsonPropertyName("lat")] public double Lat { get; set; }
    [JsonPropertyName("lng")] public double Lng { get; set; }
}

public class OutbreakRegion
{
    [JsonPropertyName("regionId")]         public string RegionId { get; set; } = "";
    [JsonPropertyName("regionName")]       public string RegionName { get; set; } = "";
    [JsonPropertyName("parentRegion")]     public string ParentRegion { get; set; } = "";
    [JsonPropertyName("totalCases")]       public long TotalCases { get; set; }
    [JsonPropertyName("newCasesLast5Min")] public int NewCasesLast5Min { get; set; }
    [JsonPropertyName("severity")]         public string Severity { get; set; } = "LOW";
    [JsonPropertyName("safeToGoOut")]      public bool SafeToGoOut { get; set; }
    [JsonPropertyName("coordinates")]      public Coordinates Coordinates { get; set; } = new();
    [JsonPropertyName("transmissionSource")] public string? TransmissionSource { get; set; }
    [JsonPropertyName("timestamp")]        public string Timestamp { get; set; } = "";
    [JsonPropertyName("activeCases")]      public long? ActiveCases { get; set; }
    [JsonPropertyName("recoveredCases")]   public long? RecoveredCases { get; set; }
    [JsonPropertyName("deathCount")]       public long? DeathCount { get; set; }
    [JsonPropertyName("trendDirection")]   public string? TrendDirection { get; set; }

    // Internal tracking — NOT serialized
    [JsonIgnore] public int PreviousNewCases { get; set; }
}

public class TransmissionEvent
{
    [JsonPropertyName("id")]                  public string Id { get; set; } = "";
    [JsonPropertyName("sourceRegionId")]      public string SourceRegionId { get; set; } = "";
    [JsonPropertyName("sourceRegionName")]    public string SourceRegionName { get; set; } = "";
    [JsonPropertyName("sourceCoordinates")]   public Coordinates SourceCoordinates { get; set; } = new();
    [JsonPropertyName("targetRegionId")]      public string TargetRegionId { get; set; } = "";
    [JsonPropertyName("targetRegionName")]    public string TargetRegionName { get; set; } = "";
    [JsonPropertyName("targetCoordinates")]   public Coordinates TargetCoordinates { get; set; } = new();
    [JsonPropertyName("timestamp")]           public string Timestamp { get; set; } = "";
    [JsonPropertyName("intensity")]           public double Intensity { get; set; }
}

public class DashboardStats
{
    [JsonPropertyName("totalIndiaCases")]      public long TotalIndiaCases { get; set; }
    [JsonPropertyName("totalActiveOutbreaks")] public int TotalActiveOutbreaks { get; set; }
    [JsonPropertyName("newCasesLast5Min")]     public int NewCasesLast5Min { get; set; }
    [JsonPropertyName("mostInfectedRegion")]   public string MostInfectedRegion { get; set; } = "";
    [JsonPropertyName("dangerLevel")]          public string DangerLevel { get; set; } = "LOW";
    [JsonPropertyName("lastUpdated")]          public string LastUpdated { get; set; } = "";
}

public class AlertNotification
{
    [JsonPropertyName("id")]         public string Id { get; set; } = "";
    [JsonPropertyName("regionName")] public string RegionName { get; set; } = "";
    [JsonPropertyName("message")]    public string Message { get; set; } = "";
    [JsonPropertyName("severity")]   public string Severity { get; set; } = "";
    [JsonPropertyName("timestamp")]  public string Timestamp { get; set; } = "";
}
