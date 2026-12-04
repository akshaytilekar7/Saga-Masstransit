using EC.Message.Commands;
using MassTransit;

namespace EC.ScreeningService.Handlers;

public class StartScreeningCommandHandler : IConsumer<StartScreeningCommand>
{
    public Task Consume(ConsumeContext<StartScreeningCommand> context)
    {
        System.Console.WriteLine($"EC.ScreeningService.Handlers Received StartScreeningCommand for CaseId {context.Message.CaseId}");
        Thread.Sleep(7);
        System.Console.WriteLine($"EC.ScreeningService.Handlers Case created with ID: {context.Message.CaseId} and Correlation ID: {context.Message.CorrelationId}");
        return Task.CompletedTask;
    }
}
