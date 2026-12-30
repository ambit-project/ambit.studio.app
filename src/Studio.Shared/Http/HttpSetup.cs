using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Studio.Shared.Http;

public static class HttpSetup
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>JSON, and one shape of all errors.</summary>
        public void AddHttp()
        {
            builder.WebHost.ConfigureKestrel(server => server.AddServerHeader = false);
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<DatabaseRefusals>();
            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                // By default a number may also come as a text, and a missing field as a null.
                options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
                options.SerializerOptions.RespectNullableAnnotations = true;
                options.SerializerOptions.RespectRequiredConstructorParameters = true;
            });
        }
    }

    extension(WebApplication app)
    {
        public void UseErrors()
        {
            app.UseExceptionHandler();
            // An unknown address or a wrong method comes from the framework without a body.
            app.UseStatusCodePages();
        }
    }
}
