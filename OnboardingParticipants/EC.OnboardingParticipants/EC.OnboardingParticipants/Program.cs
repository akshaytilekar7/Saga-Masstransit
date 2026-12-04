namespace EC.OnboardingParticipants;

public class Program
{
    public async static Task Main(string[] args)
    {
        Console.Title = "Onboarding Participants";

        var builder = Host.CreateApplicationBuilder(args);

        var rabbitMqSettings = builder.Configuration
            .GetSection("RabbitMqSettings")
            .Get<RabbitMqSettings>()
            ?? throw new InvalidOperationException("RabbitMq settings are missing.");

        builder.Services.AddParticipantServices(rabbitMqSettings);
        builder.Services.AddHostedService<Worker>();

        var app = builder.Build();
        await app.RunAsync();
    }
}
