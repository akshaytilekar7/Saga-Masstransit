using EC.Message.Commands;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace EC.OnboardingService;

public static class ServiceRegistration
{
    public static void AddOnboardingServices(this IServiceCollection services, string connectionString, RabbitMqSettings rabbitMqSettings)
    {
        // Where each command goes (queues are created by the services in Step 6).
        EndpointConvention.Map<VerifyCustomerIdsCommand>(new Uri("queue:EC.VerificationService"));
        EndpointConvention.Map<ScreenCustomerCommand>(new Uri("queue:EC.ScreeningService"));
        EndpointConvention.Map<ActivateCustomerAccountCommand>(new Uri("queue:EC.CustomerService"));
        EndpointConvention.Map<CloseCustomerAccountCommand>(new Uri("queue:EC.CustomerService"));

        services.AddDbContext<OnboardingDbContext>(options => options.UseSqlServer(connectionString));

        services.AddMassTransit(x =>
        {
            // The saga: state machine + where its state is stored.
            x.AddSagaStateMachine<OnboardingStateMachine, OnboardingState>()
                .EntityFrameworkRepository(r =>
                {
                    r.ConcurrencyMode = ConcurrencyMode.Optimistic;   // uses RowVersion
                    r.ExistingDbContext<OnboardingDbContext>();
                });

            // Outbox: state change and outgoing messages commit together.
            x.AddEntityFrameworkOutbox<OnboardingDbContext>(o =>
            {
                o.UseSqlServer();
            });

            // Apply the outbox to every receive endpoint, including the saga's.
            x.AddConfigureEndpointsCallback((context, name, cfg) =>
            {
                cfg.UseEntityFrameworkOutbox<OnboardingDbContext>(context);
            });

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitMqSettings.Uri, h =>
                {
                    h.Username(rabbitMqSettings.UserName);
                    h.Password(rabbitMqSettings.Password);
                });

                cfg.UseMessageRetry(r => r.Intervals(100, 500, 1000));   // early/out-of-order events get re-tried
                cfg.ConfigureEndpoints(context);   // creates the saga's queue
            });
        });
    }
}