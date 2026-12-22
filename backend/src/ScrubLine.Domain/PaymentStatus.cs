namespace ScrubLine.Domain;

/// <summary>Payment lifecycle: a recorded payment is either applied to a claim or rejected.</summary>
public enum PaymentStatus
{
    Recorded,
    Applied,
    Rejected
}
