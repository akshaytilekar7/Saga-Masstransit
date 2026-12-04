using EC.Message.Events;
using MassTransit;

namespace EC.OnboardingParticipants;

// TEMPORARY dev trigger: replaces the real "customer registered" publisher.
public class Worker(IBus bus, ILogger<Worker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
        => Task.Run(() => RunAsync(stoppingToken), stoppingToken);

    // Fixed Guid per scenario. The FIRST character is what the fake handlers look at:
    //   e = ID Rejected, d = ID Inconclusive, f = Screening ConfirmedHit, b = Screening PotentialMatch, other = all good.
    private static readonly (string Key, string Name, string Expected, Guid Id)[] Scenarios =
    [
        ("1", "Happy path",             "Approved",                          Guid.Parse("a0000000-0000-0000-0000-000000000001")),
        ("2", "ID rejected",            "Rejected (ID check)",               Guid.Parse("e0000000-0000-0000-0000-000000000002")),
        ("3", "ID inconclusive",        "Rejected (ID check, Inconclusive)", Guid.Parse("d0000000-0000-0000-0000-000000000003")),
        ("4", "Screening potential match", "Rejected (screening)",           Guid.Parse("b0000000-0000-0000-0000-000000000004")),
        ("5", "Screening confirmed hit",   "Rejected (screening)",           Guid.Parse("f0000000-0000-0000-0000-000000000005")),
    ];

    private async Task RunAsync(CancellationToken ct)
    {
        await Task.Delay(2000, ct); // let the bus start

        while (!ct.IsCancellationRequested)
        {
            Console.WriteLine();
            Console.WriteLine("=== Onboarding test menu ===");
            foreach (var s in Scenarios)
                Console.WriteLine($"  {s.Key}) {s.Name,-28} -> expect {s.Expected}");
            Console.Write("Choose: ");

            var input = Console.ReadLine()?.Trim();
            var scenario = Scenarios.FirstOrDefault(s => s.Key == input);
            if (scenario.Key is null)
            {
                Console.WriteLine("Unknown choice.");
                continue;
            }

            var customerId = scenario.Id;

            await bus.Publish(new CustomerRegistered
            {
                CustomerId = customerId,
                CorrelationId = customerId,
                RegisteredAtUtc = DateTime.UtcNow
            }, ct);

            logger.LogInformation("Published CustomerRegistered {CustomerId} ({Scenario})", customerId, scenario.Name);
        }
    }
}