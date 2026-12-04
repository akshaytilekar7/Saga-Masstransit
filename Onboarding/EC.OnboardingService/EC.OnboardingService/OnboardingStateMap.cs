using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EC.OnboardingService;

internal class OnboardingStateMap : SagaClassMap<OnboardingState>
{
    protected override void Configure(EntityTypeBuilder<OnboardingState> entity, ModelBuilder model)
    {
        entity.Property(x => x.CurrentState).HasMaxLength(64);
        entity.Property(x => x.RowVersion).IsRowVersion();     // optimistic concurrency
    }
}