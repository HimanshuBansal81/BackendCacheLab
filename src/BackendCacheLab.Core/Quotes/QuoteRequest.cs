namespace BackendCacheLab.Core.Quotes;

/// <summary>
/// Represents the inputs used to calculate a shipment quote.
/// </summary>
public sealed record QuoteRequest(
    string Origin,
    string Destination,
    decimal Weight,
    string ServiceType);
