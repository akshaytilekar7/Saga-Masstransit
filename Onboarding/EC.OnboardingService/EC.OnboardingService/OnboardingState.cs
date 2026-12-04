using EC.Message.Events;
using MassTransit;

namespace EC.OnboardingService;

public class OnboardingState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; } // Equal to CustomerId, so no separate CustomerId column.

    // Stored as text so the DB row is readable ("Screening", not 2).
    public string CurrentState { get; set; } = string.Empty;

    // Results collected so far (null until that step finishes).
    public IdVerificationOutcome? IdVerificationOutcome { get; set; }
    public ScreeningOutcome? ScreeningOutcome { get; set; }
    public string? RejectionReason { get; set; }

    // Audit and support: "when did it start, when did it last move".
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    // Optimistic concurrency (see below).
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

  
