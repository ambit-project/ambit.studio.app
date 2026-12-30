using Studio.Shared.Database;
using Studio.Shared.Health;
using Studio.Shared.Observability;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(server => server.AddServerHeader = false);
builder.AddTelemetry("studio-delivery");
builder.AddDatabase("studio_delivery");
builder.AddHealth();

var app = builder.Build();
app.MapHealth();
app.Run();
