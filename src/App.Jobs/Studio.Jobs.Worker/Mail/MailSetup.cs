namespace Studio.Jobs.Worker.Mail;

internal static class MailSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddMail()
        {
            builder
                .Services.AddOptions<MailOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder.Services.AddSingleton<MailSender>();
        }
    }
}
