using EC.OnboardingParticipants.Handlers;
using MassTransit;

namespace EC.OnboardingParticipants;

public static class ServiceRegistration
{
    public static void AddParticipantServices(this IServiceCollection services, RabbitMqSettings rabbitMqSettings)
    {
        services.AddMassTransit(x =>
        {
            x.AddConsumer<VerifyCustomerIdsCommandHandler>();
            x.AddConsumer<ActivateCustomerAccountHandler>();
            x.AddConsumer<CloseCustomerAccountHandler>();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitMqSettings.Uri, h =>
                {
                    h.Username(rabbitMqSettings.UserName);
                    h.Password(rabbitMqSettings.Password);
                });

                // Queue names must match the EndpointConvention mappings in the saga.
                cfg.ReceiveEndpoint("EC.VerificationService", e =>
                    e.ConfigureConsumer<VerifyCustomerIdsCommandHandler>(context));

                cfg.ReceiveEndpoint("EC.CustomerService", e =>
                {
                    e.ConfigureConsumer<ActivateCustomerAccountHandler>(context);
                    e.ConfigureConsumer<CloseCustomerAccountHandler>(context);
                });
            });
        });
    }
}