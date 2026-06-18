namespace WorkPac.Applications.Api.Contracts;

/// <summary>Submit body — only the two facts the client owns.</summary>
public sealed record SubmitApplicationRequest(string CandidateRef, string JobRef);

/// <summary>Transition body. <c>To</c> is the target status; <c>Reason</c> is required for Rejected/Withdrawn.</summary>
public sealed record TransitionRequest(string To, string? Reason);
