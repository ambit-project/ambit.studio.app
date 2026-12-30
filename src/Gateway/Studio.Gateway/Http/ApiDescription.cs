namespace Studio.Gateway.Http;

internal static class ApiDescription
{
    extension(WebApplicationBuilder builder)
    {
        public void AddApiDescription() => builder.Services.AddOpenApi("gateway");
    }

    extension(WebApplication app)
    {
        /// <summary>Only for work on the code. The front end is generated from a file in the repository.</summary>
        public void MapApiDescription()
        {
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }
        }
    }
}
