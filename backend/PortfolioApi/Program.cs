using Microsoft.EntityFrameworkCore;
using PortfolioApi.BackgroundServices;
using PortfolioApi.Data;
using PortfolioApi.Hubs;
using PortfolioApi.Services;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicy = "BlazorWasmClient";
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
    {
        // Allow credentials for SignalR negotiation.
        // Accept loopback origins for local development only.
        // Restrict this to specific origins before deploying.
        policy.SetIsOriginAllowed(origin => Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=portfolio.db"));

builder.Services.AddScoped<IPositionService, PositionService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IRebalancingService, RebalancingService>();
builder.Services.AddSingleton<ILivePriceService, LivePriceService>();
builder.Services.AddHostedService<PriceSimulatorService>();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter()));

builder.Services.AddSignalR();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    DbInitializer.Seed(db, app.Environment.ContentRootPath);
}

app.UseCors(CorsPolicy);
app.MapControllers();
app.MapHub<PriceHub>("/hubs/prices");

app.Run();
