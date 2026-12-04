using EC.ScreeningService;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

Console.Title = "Screening Service";

var builder = Host.CreateApplicationBuilder(args);

var rabbitMqSettings = builder.Configuration
    .GetSection("RabbitMqSettings")
    .Get<RabbitMqSettings>()
    ?? throw new InvalidOperationException("RabbitMq settings are missing.");

builder.Services.AddEcPersistanceServices(rabbitMqSettings);


var app = builder.Build();
await app.RunAsync();