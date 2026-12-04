using EC.Message.Commands;
using EC.Message.Events;
using MassTransit;

namespace EC.OnboardingParticipants.Handlers;

public class VerifyCustomerIdsCommandHandler : IConsumer<VerifyCustomerIdsCommand>
{
    public async Task Consume(ConsumeContext<VerifyCustomerIdsCommand> context)
    {
        var message = context.Message;
        Console.WriteLine($"[{message.CustomerId}] Verification: checking ID documents...");
        await Task.Delay(TimeSpan.FromSeconds(2));   // simulate slow external check

        // Fake rules for testing, by first Guid character: e = Rejected, d = Inconclusive, other = Verified.
        var outcome = message.CustomerId.ToString()[0] switch
        {
            'e' => IdVerificationOutcome.Rejected,
            'd' => IdVerificationOutcome.Inconclusive,
            _ => IdVerificationOutcome.Verified
        };

        Console.WriteLine($"[{message.CustomerId}] Verification: result = {outcome}");

        await context.Publish(new IdVerificationCompleted
        {
            CustomerId = message.CustomerId,
            CorrelationId = message.CorrelationId,
            Outcome = outcome
        });
    }
}