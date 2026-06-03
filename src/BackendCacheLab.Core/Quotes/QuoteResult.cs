namespace BackendCacheLab.Core.Quotes;

/// <summary>
/// Represents a calculated shipment quote.
/// </summary>
public sealed record QuoteResult(
    string Origin,
    string Destination,
    decimal Weight,
    string ServiceType,
    decimal Price,
    DateTimeOffset GeneratedAt);
