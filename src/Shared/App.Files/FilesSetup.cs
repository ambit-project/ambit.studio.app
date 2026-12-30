using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace App.Files;

public static class FilesSetup
{
    private static readonly TimeSpan ConnectLimit = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(5);

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Settings that are missing stop the program. A storage that is down does not: without it only the files are
        /// missing, and a request for one gets 503.
        /// </summary>
        public void AddFiles()
        {
            services.AddOptions<FileStoreOptions>().BindConfiguration("").ValidateDataAnnotations().ValidateOnStart();
            services.AddSingleton<IAmazonS3>(provider =>
                CreateClient(provider.GetRequiredService<IOptions<FileStoreOptions>>().Value)
            );
            services.AddSingleton<FileStore>();
            services.AddProblemDetails();
            services.AddExceptionHandler<FileProblems>();
        }
    }

    private static AmazonS3Client CreateClient(FileStoreOptions options) =>
        new(
            new BasicAWSCredentials(options.AccessKey, options.SecretKey),
            new AmazonS3Config
            {
                ServiceURL = options.Url,
                AuthenticationRegion = "us-east-1",
                // The bucket is a part of the path, because its name is not in the DNS.
                ForcePathStyle = true,
                ConnectTimeout = ConnectLimit,
                Timeout = AnswerLimit,
                // Somebody is waiting for the answer, and may repeat the request.
                MaxErrorRetry = 0,
            }
        );
}
