using System.Security.Cryptography;
using System.Text;

namespace BackendCacheLab.Core.Quotes;

/// <summary>
/// Provides deterministic quote calculation for demo and benchmark scenarios.
/// </summary>
public static class QuoteCalculator
{
    /// <summary>
    /// Calculates a deterministic fake quote from the supplied request.
    /// </summary>
    /// <param name="request">The quote request values.</param>
    /// <returns>A calculated quote result.</returns>
    public static QuoteResult Calculate(QuoteRequest request)
    {
        var normalized = Normalize(request);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        var variability = BitConverter.ToUInt32(hash, 0) % 2_500;
        var serviceMultiplier = request.ServiceType.Equals("Express", StringComparison.OrdinalIgnoreCase) ? 1.45m : 1.0m;
        var routeDistanceFactor = 1 + ((BitConverter.ToUInt32(hash, 4) % 800) / 100m);
        var price = Math.Round((request.Weight * 8.75m * serviceMultiplier) + routeDistanceFactor + (variability / 100m), 2);

        return new QuoteResult(
            request.Origin.ToUpperInvariant(),
            request.Destination.ToUpperInvariant(),
            request.Weight,
            request.ServiceType,
            price,
            TimeProvider.System.GetUtcNow());
    }

    /// <summary>
    /// Simulates a more expensive quote calculation while keeping the output deterministic.
    /// </summary>
    /// <param name="request">The quote request values.</param>
    /// <returns>A calculated quote result.</returns>
    public static QuoteResult CalculateExpensive(QuoteRequest request)
    {
        var seed = Normalize(request);
        Span<byte> buffer = stackalloc byte[32];
        Span<byte> next = stackalloc byte[32];
        SHA256.HashData(Encoding.UTF8.GetBytes(seed), buffer);

        for (var i = 0; i < 1_000; i++)
        {
            SHA256.HashData(buffer, next);
            next.CopyTo(buffer);
        }

        return Calculate(request);
    }

    private static string Normalize(QuoteRequest request)
    {
        return string.Join(
            '|',
            request.Origin.Trim().ToUpperInvariant(),
            request.Destination.Trim().ToUpperInvariant(),
            request.Weight.ToString("0.###"),
            request.ServiceType.Trim().ToUpperInvariant());
    }
}
