using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Marketing;

/// <summary>The content of files of marketing requests. All the rest of marketing is made from the database.</summary>
internal static class RequestFilesSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddRequestFiles()
        {
            builder.Services.AddSingleton<RequestFileStore>();
            builder.Services.AddSingleton<FilePlaces>();
        }
    }

    extension(IEndpointRouteBuilder routes)
    {
        public void MapRequestFiles()
        {
            var files = routes
                .MapGroup("/api/marketing/requests/{requestId:guid}/files")
                .WithTags("Marketing files")
                .RequirePermission("marketing.view")
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status429TooManyRequests)
                .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
            AddRequestFile.Map(files);
            ReadRequestFile.Map(files);
        }
    }
}
