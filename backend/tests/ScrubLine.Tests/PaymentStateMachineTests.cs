using ScrubLine.Domain;

namespace ScrubLine.Tests;

public class PaymentStateMachineTests
{
    [Fact]
    public void RecordedPaymentCanBeApplied()
    {
        var payment = new Payment(Guid.NewGuid(), 100m);
        payment.TransitionTo(PaymentStatus.Applied);
        Assert.Equal(PaymentStatus.Applied, payment.Status);
    }

    [Fact]
    public void RecordedPaymentCanBeRejected()
    {
        var payment = new Payment(Guid.NewGuid(), 100m);
        payment.TransitionTo(PaymentStatus.Rejected);
        Assert.Equal(PaymentStatus.Rejected, payment.Status);
    }

    [Theory]
    [InlineData(PaymentStatus.Applied, PaymentStatus.Rejected)]
    [InlineData(PaymentStatus.Applied, PaymentStatus.Recorded)]
    [InlineData(PaymentStatus.Rejected, PaymentStatus.Applied)]
    [InlineData(PaymentStatus.Rejected, PaymentStatus.Recorded)]
    public void TerminalPaymentsCannotMove(PaymentStatus from, PaymentStatus to)
    {
        var payment = new Payment(Guid.NewGuid(), 100m);
        payment.TransitionTo(from);
        Assert.Throws<InvalidTransitionException>(() => payment.TransitionTo(to));
    }

    [Fact]
    public void NonPositivePaymentIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Payment(Guid.NewGuid(), 0m));
    }
}
