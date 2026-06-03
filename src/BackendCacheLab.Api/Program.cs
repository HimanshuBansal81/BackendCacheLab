using BackendCacheLab.Core;
using BackendCacheLab.Core.Quotes;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(new LruCache<QuoteRequest, QuoteResult>(capacity: 100));

var app = builder.Build();

app.MapGet("/", () => Results.Redirect("/cache/stats"));

app.MapGet(
    "/quotes",
    (
        string origin,
        string destination,
        decimal weight,
        string serviceType,
        LruCache<QuoteRequest, QuoteResult> cache) =>
    {
        if (weight <= 0)
        {
            return Results.BadRequest(new { error = "Weight must be greater than zero." });
        }

        var request = new QuoteRequest(
            origin.Trim().ToUpperInvariant(),
            destination.Trim().ToUpperInvariant(),
            weight,
            serviceType.Trim());

        var expiredRemovalsBefore = cache.CacheStats.ExpiredRemovals;
        if (cache.TryGet(request, out var cachedQuote) && cachedQuote is not null)
        {
            return Results.Ok(QuoteResponse.From(cachedQuote, "HIT"));
        }

        var cacheStatus = cache.CacheStats.ExpiredRemovals > expiredRemovalsBefore
            ? "MISS_EXPIRED"
            : "MISS";

        var quote = QuoteCalculator.CalculateExpensive(request);
        cache.Set(request, quote, TimeSpan.FromMinutes(5));

        return Results.Ok(QuoteResponse.From(quote, cacheStatus));
    });

app.MapGet("/cache/stats", (LruCache<QuoteRequest, QuoteResult> cache) => cache.CacheStats);

app.MapDelete(
    "/cache",
    (LruCache<QuoteRequest, QuoteResult> cache) =>
    {
        cache.Clear();
        return Results.NoContent();
    });

app.Run();

internal sealed record QuoteResponse(
    string Origin,
    string Destination,
    decimal Weight,
    string ServiceType,
    decimal Price,
    string CacheStatus,
    DateTimeOffset GeneratedAt)
{
    public static QuoteResponse From(QuoteResult quote, string cacheStatus)
    {
        return new QuoteResponse(
            quote.Origin,
            quote.Destination,
            quote.Weight,
            quote.ServiceType,
            quote.Price,
            cacheStatus,
            quote.GeneratedAt);
    }
}
