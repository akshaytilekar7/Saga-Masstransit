using EC.Message.Commands;
using EC.ScreeningService.Handlers;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;

namespace EC.ScreeningService;

public static class ServiceRegistration
{
    public static void AddEcPersistanceServices(this IServiceCollection services, RabbitMqSettings rabbitMqSettings)
    {
        services.AddMassTransit(x =>
        {
            x.AddConsumer<StartScreeningCommandHandler>();
            x.AddConsumers(typeof(StartScreeningCommand).Assembly);

            x.AddConsumer<ScreenCustomerCommandHandler>();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitMqSettings.Uri, h =>
                {
                    h.Username(rabbitMqSettings.UserName);
                    h.Password(rabbitMqSettings.Password);
                });

                cfg.ReceiveEndpoint("EC.ScreeningService", e =>
                {
                    e.ConfigureConsumer<StartScreeningCommandHandler>(context);
                    e.ConfigureConsumer<ScreenCustomerCommandHandler>(context);
                });
            });
        });
    }
}
