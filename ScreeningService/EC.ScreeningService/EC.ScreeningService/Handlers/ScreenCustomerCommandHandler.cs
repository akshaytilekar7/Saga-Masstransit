using EC.Message.Commands;
using EC.Message.Events;
using MassTransit;

namespace EC.ScreeningService.Handlers;

public class ScreenCustomerCommandHandler : IConsumer<ScreenCustomerCommand>
{
    public async Task Consume(ConsumeContext<ScreenCustomerCommand> context)
    {
        var message = context.Message;
        System.Console.WriteLine($"[{message.CustomerId}] Screening: checking sanctions and watchlists...");
        await Task.Delay(TimeSpan.FromSeconds(3));   // simulate slow external check

        // Fake rules for testing, by first Guid character: f = ConfirmedHit, b = PotentialMatch, other = Clear.
        var outcome = message.CustomerId.ToString()[0] switch
        {
            'f' => ScreeningOutcome.ConfirmedHit,
            'b' => ScreeningOutcome.PotentialMatch,
            _ => ScreeningOutcome.Clear
        };

        System.Console.WriteLine($"[{message.CustomerId}] Screening: result = {outcome}");

        await context.Publish(new CustomerScreeningCompleted
        {
            CustomerId = message.CustomerId,
            CorrelationId = message.CorrelationId,
            Outcome = outcome
        });
    }
}