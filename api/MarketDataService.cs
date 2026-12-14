using System.Text.Json;
using Exposure;

public record Security(string Symbol, string Name, string Issuer, string Kind, string Currency, string? Feed, string Source);
public record Series(Security Security, Price[] Prices, string? Error);
public static class MarketDataService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(12), DefaultRequestHeaders = { { "User-Agent", "Mozilla/5.0 BTC-Lens-PersonalResearch/1.0" } } };
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTimeOffset NextAttempt;
    private static object? Cached;
    public static readonly Security[] Catalog = [
        new("BTC", "Bitcoin", "Bitcoin", "Benchmark", "USD", "BTC-USD", "https://finance.yahoo.com/quote/BTC-USD/"),
        new("MSTR", "Strategy", "Strategy", "Common", "USD", "MSTR", "https://www.strategy.com/"),
        new("ASST", "Strive", "Strive", "Common", "USD", "ASST", "https://strive.com/treasury"),
        new("STRF", "Strife", "Strategy", "Preferred", "USD", "STRF", "https://www.strategy.com/strf"),
        new("STRC", "Stretch", "Strategy", "Preferred", "USD", "STRC", "https://www.strategy.com/strc"),
        new("STRE", "Stream", "Strategy", "Preferred", "EUR", null, "https://www.strategy.com/stre"),
        new("STRK", "Strike", "Strategy", "Preferred", "USD", "STRK", "https://www.strategy.com/strk"),
        new("STRD", "Stride", "Strategy", "Preferred", "USD", "STRD", "https://www.strategy.com/strd"),
        new("SATA", "Strive variable rate", "Strive", "Preferred", "USD", "SATA", "https://strive.com/sata/"),
        new("SATS", "Strive 15% preferred", "Strive", "Preferred", "USD", "SATS", "https://strive.com/sats/")
    ];

    public static async Task<object> GetSnapshot()
    {
        await Gate.WaitAsync();
        try
        {
            if (Cached is null || DateTimeOffset.UtcNow >= NextAttempt)
            {
                // One batch/hour/process; no user-controlled symbols, fan-out, timer, or force-refresh endpoint.
                var series = await Task.WhenAll(Catalog.Select(Fetch));
                var btc = series[0].Prices;
                Cached = new {
                    fetchedAt = DateTimeOffset.UtcNow,
                    provider = "Yahoo Finance · daily closes / preferred dividend-adjusted returns",
                    securities = series.Select(s => new {
                        symbol = s.Security.Symbol, name = s.Security.Name, issuer = s.Security.Issuer,
                        kind = s.Security.Kind, currency = s.Security.Currency, source = s.Security.Source,
                        price = s.Prices.LastOrDefault()?.Close,
                        asOf = s.Prices.LastOrDefault()?.Date.ToString("yyyy-MM-dd"),
                        error = s.Error,
                        returnBasis = s.Security.Kind == "Preferred" ? "dividend-adjusted" : "price",
                        windows = Windows(s, btc, s.Security.Kind == "Preferred"),
                        priceWindows = s.Security.Kind == "Preferred" ? Windows(s, btc, false) : null
                    }).ToArray()
                };
                NextAttempt = DateTimeOffset.UtcNow.AddHours(1);
            }
            return Cached!;
        }
        finally { Gate.Release(); }
    }

    private static Dictionary<string, Fit?> Windows(Series series, Price[] btc, bool includeDividends) =>
        new[] { 30, 90, 180 }.ToDictionary(days => days.ToString(),
            days => series.Security.Symbol == "BTC" ? null : Analytics.Regress(series.Prices, btc, days, includeDividends));

    private static async Task<Series> Fetch(Security security)
    {
        if (security.Feed is null) return new(security, [], "Euro MTF history unavailable in this feed; no USD beta estimated.");
        try
        {
            var url = $"https://query2.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(security.Feed)}?interval=1d&range=1y&includeAdjustedClose=true";
            using var response = await Client.GetAsync(url);
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var result = doc.RootElement.GetProperty("chart").GetProperty("result")[0];
            if (result.GetProperty("meta").GetProperty("currency").GetString() != security.Currency)
                return new(security, [], "Provider currency mismatch; data rejected.");
            var meta = result.GetProperty("meta");
            var issuerName = meta.TryGetProperty("longName", out var longName) ? longName.GetString() : null;
            var expectedName = security.Symbol == "BTC" ? "Bitcoin" : security.Issuer;
            if (issuerName is null || !issuerName.Contains(expectedName, StringComparison.OrdinalIgnoreCase))
                return new(security, [], "Provider listing identity mismatch; data rejected.");
            return ParseHistory(security, result, DateTimeOffset.UtcNow);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException or TimeZoneNotFoundException or IndexOutOfRangeException)
        { return new(security, [], "Price history unavailable. The keyless provider may be blocking requests or lack this listing."); }
    }

    public static Series ParseHistory(Security security, JsonElement result, DateTimeOffset now)
    {
        var timestamps = result.GetProperty("timestamp").EnumerateArray().ToArray();
        var indicators = result.GetProperty("indicators");
        var closes = indicators.GetProperty("quote")[0].GetProperty("close").EnumerateArray().ToArray();
        JsonElement[] adjusted = [];
        if (indicators.TryGetProperty("adjclose", out var blocks) && blocks.ValueKind == JsonValueKind.Array &&
            blocks.GetArrayLength() > 0 && blocks[0].ValueKind == JsonValueKind.Object && blocks[0].TryGetProperty("adjclose", out var values) &&
            values.ValueKind == JsonValueKind.Array)
            adjusted = values.EnumerateArray().ToArray();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(result.GetProperty("meta").GetProperty("exchangeTimezoneName").GetString()!);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var prices = new List<Price>();
        for (int i = 0; i < Math.Min(timestamps.Length, closes.Length); i++)
        {
            var time = TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(timestamps[i].GetInt64()), zone);
            var day = DateOnly.FromDateTime(time.DateTime);
            // Never regress on a partial current-day bar.
            if (day >= today || closes[i].ValueKind != JsonValueKind.Number) continue;
            var close = closes[i].GetDouble();
            if (!double.IsFinite(close) || close <= 0) continue;
            double? adjustedClose = i < adjusted.Length && adjusted[i].ValueKind == JsonValueKind.Number
                ? adjusted[i].GetDouble() : null;
            if (adjustedClose is not null && (!double.IsFinite(adjustedClose.Value) || adjustedClose <= 0)) adjustedClose = null;
            prices.Add(new(day, close, adjustedClose));
        }
        var unique = prices.GroupBy(p => p.Date).Select(g => g.Last()).OrderBy(p => p.Date).ToArray();
        var error = unique.Length == 0 ? "No completed daily history returned."
            : security.Kind == "Preferred" && unique.Any(p => p.AdjustedClose is null)
                ? "Dividend-adjusted history is incomplete; affected regression windows are unavailable. Price-only comparison remains available." : null;
        return new(security, unique, error);
    }

}
