namespace WorkPac.Applications.Domain.Common;

/// <summary>A monetary amount. Pay/charge rates are snapshotted onto a Placement.</summary>
public sealed record Money(decimal Amount, string Currency);
