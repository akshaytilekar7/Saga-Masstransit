using EC.Message.Commands;
using MassTransit;

namespace EC.OnboardingParticipants.Handlers;

public class ActivateCustomerAccountHandler : IConsumer<ActivateCustomerAccountCommand>
{
    public async Task Consume(ConsumeContext<ActivateCustomerAccountCommand> context)
    {
        Console.WriteLine($"[{context.Message.CustomerId}] Customer: activating account...");
        await Task.Delay(TimeSpan.FromSeconds(1));   // simulate DB update

        // Real life: set Customer.Status = Active in the Customer database.
        Console.WriteLine($"[{context.Message.CustomerId}] Customer: account ACTIVATED");
    }
}

public class CloseCustomerAccountHandler : IConsumer<CloseCustomerAccountCommand>
{
    public async Task Consume(ConsumeContext<CloseCustomerAccountCommand> context)
    {
        Console.WriteLine($"[{context.Message.CustomerId}] Customer: closing account...");
        await Task.Delay(TimeSpan.FromSeconds(1));   // simulate DB update

        Console.WriteLine($"[{context.Message.CustomerId}] Customer: account CLOSED. Reason: {context.Message.Reason}");
    }
}