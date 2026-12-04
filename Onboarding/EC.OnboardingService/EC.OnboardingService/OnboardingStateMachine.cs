using EC.Message.Commands;
using EC.Message.Events;
using MassTransit;

namespace EC.OnboardingService;

public class OnboardingStateMachine : MassTransitStateMachine<OnboardingState>
{
    public OnboardingStateMachine()
    {
        InstanceState(x => x.CurrentState);

        Event(() => CustomerRegistered, x =>
            x.CorrelateById(ctx => ctx.Message.CorrelationId)
             .SelectId(ctx => ctx.Message.CorrelationId));

        Event(() => IdVerificationCompleted, x =>
            x.CorrelateById(ctx => ctx.Message.CorrelationId)
             .OnMissingInstance(m => m.Fault()));   // saga row not committed yet -> fault -> retry

        Event(() => CustomerScreeningCompleted, x =>
            x.CorrelateById(ctx => ctx.Message.CorrelationId)
             .OnMissingInstance(m => m.Fault()));

        // STEP 1: customer registered -> ask for ID verification
        Initially(
            When(CustomerRegistered)
                .Then(ctx =>
                {
                    ctx.Saga.CreatedAtUtc = DateTime.UtcNow;
                    ctx.Saga.UpdatedAtUtc = ctx.Saga.CreatedAtUtc;
                    Console.WriteLine($"[{ctx.Saga.CorrelationId}] Registered -> asking Verification to check ID (VerifyingId)");
                })
                .Send(ctx => new VerifyCustomerIdsCommand
                {
                    CustomerId = ctx.Saga.CorrelationId,
                    CorrelationId = ctx.Saga.CorrelationId
                })
                .TransitionTo(VerifyingId));

        // STEP 2: ID result
        During(VerifyingId,
            When(IdVerificationCompleted, ctx => ctx.Message.Outcome == IdVerificationOutcome.Verified)
                .Then(ctx =>
                {
                    ctx.Saga.IdVerificationOutcome = ctx.Message.Outcome;
                    ctx.Saga.UpdatedAtUtc = DateTime.UtcNow;
                })
                .Then(ctx => Console.WriteLine($"[{ctx.Saga.CorrelationId}] ID verified -> asking Screening to check customer (Screening)"))
                .Send(ctx => new ScreenCustomerCommand
                {
                    CustomerId = ctx.Saga.CorrelationId,
                    CorrelationId = ctx.Saga.CorrelationId
                })
                .TransitionTo(Screening),

            // FAIL path 1
            When(IdVerificationCompleted, ctx => ctx.Message.Outcome != IdVerificationOutcome.Verified)
                .Then(ctx =>
                {
                    ctx.Saga.IdVerificationOutcome = ctx.Message.Outcome;
                    ctx.Saga.RejectionReason = "ID verification failed";
                    Console.WriteLine($"[{ctx.Saga.CorrelationId}] ID verification FAILED -> closing account (Rejected)");
                    ctx.Saga.UpdatedAtUtc = DateTime.UtcNow;
                })
                .Send(ctx => new CloseCustomerAccountCommand
                {
                    CustomerId = ctx.Saga.CorrelationId,
                    CorrelationId = ctx.Saga.CorrelationId,
                    Reason = ctx.Saga.RejectionReason!
                })
                .Publish(ctx => new CustomerOnboardingRejected
                {
                    CustomerId = ctx.Saga.CorrelationId,
                    CorrelationId = ctx.Saga.CorrelationId,
                    Reason = ctx.Saga.RejectionReason!
                })
                .TransitionTo(Rejected));

        // STEP 3: screening result
        During(Screening,
            // HAPPY path
            When(CustomerScreeningCompleted, ctx => ctx.Message.Outcome == ScreeningOutcome.Clear)
                .Then(ctx =>
                {
                    ctx.Saga.ScreeningOutcome = ctx.Message.Outcome;
                    ctx.Saga.UpdatedAtUtc = DateTime.UtcNow;
                })
                .Then(ctx => Console.WriteLine($"[{ctx.Saga.CorrelationId}] Screening clear -> activating account (Approved)"))
                .Send(ctx => new ActivateCustomerAccountCommand
                {
                    CustomerId = ctx.Saga.CorrelationId,
                    CorrelationId = ctx.Saga.CorrelationId
                })
                .Publish(ctx => new CustomerOnboardingApproved
                {
                    CustomerId = ctx.Saga.CorrelationId,
                    CorrelationId = ctx.Saga.CorrelationId
                })
                .TransitionTo(Approved),

            // FAIL path 2
            When(CustomerScreeningCompleted, ctx => ctx.Message.Outcome != ScreeningOutcome.Clear)
                .Then(ctx =>
                {
                    ctx.Saga.ScreeningOutcome = ctx.Message.Outcome;
                    ctx.Saga.RejectionReason = "Screening hit";
                    Console.WriteLine($"[{ctx.Saga.CorrelationId}] Screening HIT -> closing account (Rejected)");
                    ctx.Saga.UpdatedAtUtc = DateTime.UtcNow;
                })
                .Send(ctx => new CloseCustomerAccountCommand
                {
                    CustomerId = ctx.Saga.CorrelationId,
                    CorrelationId = ctx.Saga.CorrelationId,
                    Reason = ctx.Saga.RejectionReason!
                })
                .Publish(ctx => new CustomerOnboardingRejected
                {
                    CustomerId = ctx.Saga.CorrelationId,
                    CorrelationId = ctx.Saga.CorrelationId,
                    Reason = ctx.Saga.RejectionReason!
                })
                .TransitionTo(Rejected));
    }

    // States
    public State VerifyingId { get; private set; } = null!;
    public State Screening { get; private set; } = null!;
    public State Approved { get; private set; } = null!;
    public State Rejected { get; private set; } = null!;

    // Events
    public Event<CustomerRegistered> CustomerRegistered { get; private set; } = null!;
    public Event<IdVerificationCompleted> IdVerificationCompleted { get; private set; } = null!;
    public Event<CustomerScreeningCompleted> CustomerScreeningCompleted { get; private set; } = null!;
}