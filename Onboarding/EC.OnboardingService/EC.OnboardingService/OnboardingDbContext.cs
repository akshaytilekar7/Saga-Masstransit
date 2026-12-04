using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;

namespace EC.OnboardingService;

public class OnboardingDbContext : SagaDbContext
{
    public OnboardingDbContext(DbContextOptions<OnboardingDbContext> options)
        : base(options)
    {
    }

    // Tells MassTransit which saga maps to a table.
    protected override IEnumerable<ISagaClassMap> Configurations
    {
        get { yield return new OnboardingStateMap(); }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Outbox and inbox tables, the same three you have in EC_POC_DB.
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}