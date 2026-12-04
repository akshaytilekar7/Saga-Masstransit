namespace EC.OnboardingService;


public class Program
{
    public async static Task Main(string[] args)
    {
        Console.Title = "Onboarding Saga";

        var builder = Host.CreateApplicationBuilder(args);

        var rabbitMqSettings = builder.Configuration
            .GetSection("RabbitMqSettings")
            .Get<RabbitMqSettings>()
            ?? throw new InvalidOperationException("RabbitMq settings are missing.");

        var connectionString = builder.Configuration.GetConnectionString("AppConnectionString")
            ?? throw new InvalidOperationException("Connection string is missing.");

        builder.Services.AddOnboardingServices(connectionString, rabbitMqSettings);

        var app = builder.Build();
        await app.RunAsync();
    }
}
