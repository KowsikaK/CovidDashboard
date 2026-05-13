using System.Text.Json;
using CovidDashboard.Api.Data;
using CovidDashboard.Api.Hubs;
using CovidDashboard.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ── CORS ──────────────────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(
                  "http://localhost:4200",   // Angular dev server
                  "https://localhost:4200"
              )
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();           // Required for SignalR WebSocket upgrade
    });
});

// ── SignalR ───────────────────────────────────────────────────────────────────
builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.PayloadSerializerOptions.WriteIndented        = false;
    });

// ── Application services ──────────────────────────────────────────────────────
builder.Services.AddSingleton<IOutbreakDataStore, OutbreakDataStore>();
builder.Services.AddHostedService<OutbreakSimulationService>();

// ── Controllers + JSON ────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

// ── Swagger / OpenAPI ─────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "COVID Outbreak Dashboard API", Version = "v1" });
});

var app = builder.Build();

// ── Seed the data store ───────────────────────────────────────────────────────
{
    var store = app.Services.GetRequiredService<IOutbreakDataStore>();
    foreach (var region in SeedData.GetRegions())
        store.UpsertRegion(region);

    app.Logger.LogInformation("Seeded {Count} regions", SeedData.GetRegions().Count());
}

// ── Middleware pipeline ───────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors();

// ── Controllers ───────────────────────────────────────────────────────────────
app.MapControllers();

// ── SignalR Hub ───────────────────────────────────────────────────────────────
app.MapHub<OutbreakHub>("/outbreak-hub");

app.Run();
