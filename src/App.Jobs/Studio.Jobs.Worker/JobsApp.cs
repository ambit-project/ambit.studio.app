using App.Files;
using JasperFx;
using Studio.Jobs.Worker.Mail;
using Studio.Jobs.Worker.Messaging;
using Studio.Jobs.Worker.Offers;
using Studio.Jobs.Worker.Tasks;
using Studio.Shared.Database;
using Studio.Shared.Health;
using Studio.Shared.Http;
using Studio.Shared.Observability;
using Studio.Shared.Sessions;

namespace Studio.Jobs.Worker;

/// <summary>The worker in steps. Over HTTP it says whether it is well, and how the tasks are doing.</summary>
internal static class JobsApp
{
    public static async Task<int> RunAsync(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        AddParts(builder);

        var app = builder.Build();
        app.UseErrors();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealth();
        app.MapServiceApi("jobs", permission: "jobs.view");

        // Writes Internal/Generated again, after a change of a message or of its handler: dotnet run -- codegen write
        if (args is ["codegen", ..])
        {
            return await app.RunJasperFxCommands(args);
        }
        await app.RunAsync();
        return 0;
    }

    private static void AddParts(WebApplicationBuilder builder)
    {
        builder.AddTelemetry("studio-jobs", MessagingSetup.Telemetry);
        builder.AddDatabase("studio-jobs");
        builder.AddHealth();
        builder.AddHttp();
        builder.AddServiceSessions();
        builder.AddServiceApi("jobs");
        builder.Services.AddFiles();
        builder.AddTasks();
        builder.AddMail();
        builder.AddOffers();
        builder.AddMessaging();
    }
}
