namespace ScrubLine.Domain;

/// <summary>Thrown when a state machine is asked for a transition it does not allow.</summary>
public sealed class InvalidTransitionException(string message) : Exception(message);
