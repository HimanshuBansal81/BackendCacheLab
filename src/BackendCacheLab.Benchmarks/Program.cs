using BackendCacheLab.Core;
using BackendCacheLab.Core.Quotes;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

BenchmarkRunner.Run<QuoteCalculationBenchmarks>();

[MemoryDiagnoser]
public class QuoteCalculationBenchmarks
{
    private static readonly QuoteRequest Request = new("DEL", "BOM", 10m, "Express");
    private readonly LruCache<QuoteRequest, QuoteResult> _cache = new(capacity: 100);

    [GlobalSetup]
    public void GlobalSetup()
    {
        _cache.Set(Request, QuoteCalculator.CalculateExpensive(Request), TimeSpan.FromMinutes(5));
    }

    [Benchmark(Baseline = true)]
    public QuoteResult WithoutCache()
    {
        return QuoteCalculator.CalculateExpensive(Request);
    }

    [Benchmark]
    public QuoteResult WithCache()
    {
        if (_cache.TryGet(Request, out var quote) && quote is not null)
        {
            return quote;
        }

        quote = QuoteCalculator.CalculateExpensive(Request);
        _cache.Set(Request, quote, TimeSpan.FromMinutes(5));
        return quote;
    }
}
