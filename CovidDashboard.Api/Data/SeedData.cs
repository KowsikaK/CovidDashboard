using CovidDashboard.Api.Models;

namespace CovidDashboard.Api.Data;

/// <summary>
/// Seed data derived from Latest_Covid-19_India_Status.csv
/// Multi-city states are split proportionally:
///   Tamil Nadu  (3 cities): Chennai 60%, Coimbatore 25%, Madurai 15%
///   Maharashtra (2 cities): Mumbai 67%, Pune 33%
///   Uttar Pradesh(2 cities): Lucknow 65%, Varanasi 35%
///   Gujarat     (2 cities): Ahmedabad 62%, Surat 38%
/// </summary>
public static class SeedData
{
    // Raw CSV values for states (Total, Active, Discharged, Deaths)
    private record CsvRow(long Total, long Active, long Discharged, long Deaths);

    private static readonly Dictionary<string, CsvRow> CsvStates = new()
    {
        ["Maharashtra"]    = new(6627228, 0, 6497897, 129361),
        ["Delhi"]          = new(2009195, 0, 1970895, 26519),
        ["Karnataka"]      = new(4028534, 0, 3993264, 40148),
        ["Tamil Nadu"]     = new(3570795, 0, 3532670, 38105),
        ["West Bengal"]    = new(2104399, 0, 2082948, 21443),
        ["Telangana"]      = new(827160,  0, 822702,  4438),
        ["Gujarat"]        = new(1249771, 0, 1235778, 10993),
        ["Rajasthan"]      = new(1325954, 0, 1316539, 9414),
        ["Uttar Pradesh"]  = new(2103804, 1, 2079479, 23327),
        ["Madhya Pradesh"] = new(1053365, 0, 1043467, 10898),
        ["Punjab"]         = new(761450,  3, 744948,  16499),
        ["Kerala"]         = new(6957399, 5, 6887736, 69658),
        ["Odisha"]         = new(1316054, 0, 1306942, 9111),
        ["Assam"]          = new(746159,  5, 738119,  8035),
        ["Haryana"]        = new(1010452, 0, 999990,  10459),
    };

    private static OutbreakRegion Make(
        string regionId, string regionName, string parentRegion,
        double lat, double lng,
        CsvRow csv, double fraction,
        string? transmissionSource = null) => new()
    {
        RegionId           = regionId,
        RegionName         = regionName,
        ParentRegion       = parentRegion,
        Coordinates        = new Coordinates { Lat = lat, Lng = lng },
        TotalCases         = (long)(csv.Total * fraction),
        ActiveCases        = (long)(csv.Active * fraction),
        RecoveredCases     = (long)(csv.Discharged * fraction),
        DeathCount         = (long)(csv.Deaths * fraction),
        NewCasesLast5Min   = 0,
        Severity           = "LOW",
        SafeToGoOut        = true,
        TransmissionSource = transmissionSource,
        Timestamp          = DateTime.UtcNow.ToString("o"),
        TrendDirection     = "STABLE",
    };

    public static IEnumerable<OutbreakRegion> GetRegions()
    {
        var mh = CsvStates["Maharashtra"];
        var dl = CsvStates["Delhi"];
        var ka = CsvStates["Karnataka"];
        var tn = CsvStates["Tamil Nadu"];
        var wb = CsvStates["West Bengal"];
        var tg = CsvStates["Telangana"];
        var gj = CsvStates["Gujarat"];
        var rj = CsvStates["Rajasthan"];
        var up = CsvStates["Uttar Pradesh"];
        var mp = CsvStates["Madhya Pradesh"];
        var pb = CsvStates["Punjab"];
        var kl = CsvStates["Kerala"];
        var od = CsvStates["Odisha"];
        var as_ = CsvStates["Assam"];
        var hr = CsvStates["Haryana"];

        return new[]
        {
            Make("MH-MUMBAI",     "Mumbai",      "Maharashtra",  19.0760, 72.8777, mh,  0.67, null),
            Make("MH-PUNE",       "Pune",        "Maharashtra",  18.5204, 73.8567, mh,  0.33, "Mumbai"),
            Make("DL-DELHI",      "Delhi",       "Delhi",        28.6139, 77.2090, dl,  1.00, "Mumbai"),
            Make("KA-BENGALURU",  "Bengaluru",   "Karnataka",    12.9716, 77.5946, ka,  1.00, "Mumbai"),
            Make("TN-CHENNAI",    "Chennai",     "Tamil Nadu",   13.0827, 80.2707, tn,  0.60, "Bengaluru"),
            Make("TN-COIMBATORE", "Coimbatore",  "Tamil Nadu",   11.0168, 76.9558, tn,  0.25, "Chennai"),
            Make("TN-MADURAI",    "Madurai",     "Tamil Nadu",    9.9252, 78.1198, tn,  0.15, "Chennai"),
            Make("WB-KOLKATA",    "Kolkata",     "West Bengal",  22.5726, 88.3639, wb,  1.00, "Delhi"),
            Make("TG-HYDERABAD",  "Hyderabad",   "Telangana",    17.3850, 78.4867, tg,  1.00, "Bengaluru"),
            Make("GJ-AHMEDABAD",  "Ahmedabad",   "Gujarat",      23.0225, 72.5714, gj,  0.62, "Mumbai"),
            Make("GJ-SURAT",      "Surat",       "Gujarat",      21.1702, 72.8311, gj,  0.38, "Ahmedabad"),
            Make("RJ-JAIPUR",     "Jaipur",      "Rajasthan",    26.9124, 75.7873, rj,  1.00, "Delhi"),
            Make("UP-LUCKNOW",    "Lucknow",     "Uttar Pradesh",26.8467, 80.9462, up,  0.65, "Delhi"),
            Make("UP-VARANASI",   "Varanasi",    "Uttar Pradesh",25.3176, 82.9739, up,  0.35, "Lucknow"),
            Make("MP-BHOPAL",     "Bhopal",      "Madhya Pradesh",23.2599,77.4126, mp,  1.00, null),
            Make("PB-AMRITSAR",   "Amritsar",    "Punjab",       31.6340, 74.8723, pb,  1.00, "Delhi"),
            Make("KL-KOCHI",      "Kochi",       "Kerala",        9.9312, 76.2673, kl,  1.00, null),
            Make("OR-BHUBANESWAR","Bhubaneswar", "Odisha",       20.2961, 85.8245, od,  1.00, null),
            Make("AS-GUWAHATI",   "Guwahati",    "Assam",        26.1445, 91.7362, as_, 1.00, null),
            Make("HR-GURUGRAM",   "Gurugram",    "Haryana",      28.4595, 77.0266, hr,  1.00, "Delhi"),
        };
    }
}
