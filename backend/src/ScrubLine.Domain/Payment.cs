namespace ScrubLine.Domain;

/// <summary>A payment recorded against a claim, with its own small state machine.</summary>
public sealed class Payment
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ClaimId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Recorded;

    private Payment()
    {
    }

    public Payment(Guid claimId, decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be positive");
        }
        ClaimId = claimId;
        Amount = amount;
    }

    public void TransitionTo(PaymentStatus next)
    {
        var allowed = Status == PaymentStatus.Recorded
                      && next is PaymentStatus.Applied or PaymentStatus.Rejected;
        if (!allowed)
        {
            throw new InvalidTransitionException(
                $"Payment in status {Status} cannot move to {next}");
        }
        Status = next;
    }
}
