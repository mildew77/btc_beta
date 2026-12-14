using System.Text.Json.Serialization;
namespace Exposure;
public record Price(DateOnly Date, double Close, double? AdjustedClose = null);
public record Fit(
    [property: JsonPropertyName("beta")] double Beta,
    [property: JsonPropertyName("rSquared")] double RSquared,
    [property: JsonPropertyName("standardError")] double StandardError,
    [property: JsonPropertyName("observations")] int Observations,
    [property: JsonPropertyName("start")] string Start,
    [property: JsonPropertyName("end")] string End);
public static class Analytics
{
    public static Fit? Regress(IReadOnlyList<Price> asset, IReadOnlyList<Price> btc, int days, bool includeDividends = false)
    {
        if (asset.Count == 0 || btc.Count == 0) return null;
        var benchmark = btc.ToDictionary(p => p.Date, p => p.Close);
        var end = asset.Max(p => p.Date);
        var cutoff = end.AddDays(-days);
        // Pair prices first: a Monday return must match Friday-to-Monday BTC, not Sunday-to-Monday.
        var common = asset.Where(p => benchmark.ContainsKey(p.Date)).OrderBy(p => p.Date).ToArray();
        var pairs = new List<(double X, double Y)>();
        DateOnly? start = null, finish = null;
        for (int i = 1; i < common.Length; i++)
        {
            var a = common[i - 1]; var b = common[i];
            if (b.Date < cutoff || b.Date.DayNumber - a.Date.DayNumber > 7) continue;
            var x = benchmark[b.Date] / benchmark[a.Date] - 1;
            // Adjusted closes encode provider dividend/split adjustments. Never add cash again.
            // A missing adjusted bar invalidates this window rather than reverting to price returns.
            var previous = includeDividends ? a.AdjustedClose : a.Close;
            var current = includeDividends ? b.AdjustedClose : b.Close;
            if (previous is null || current is null || !double.IsFinite(previous.Value) ||
                !double.IsFinite(current.Value) || previous <= 0 || current <= 0) return null;
            var y = current.Value / previous.Value - 1;
            if (!double.IsFinite(x) || !double.IsFinite(y)) continue;
            pairs.Add((x, y)); start ??= a.Date; finish = b.Date;
        }
        if (pairs.Count < 20) return null;
        var mx = pairs.Average(p => p.X); var my = pairs.Average(p => p.Y);
        var xx = pairs.Sum(p => Math.Pow(p.X - mx, 2));
        var yy = pairs.Sum(p => Math.Pow(p.Y - my, 2));
        var xy = pairs.Sum(p => (p.X - mx) * (p.Y - my));
        if (xx < 1e-12 || yy < 1e-12) return null;
        var beta = xy / xx;
        var residual = pairs.Sum(p => Math.Pow(p.Y - my - beta * (p.X - mx), 2));
        return new(beta, Math.Clamp(xy * xy / (xx * yy), 0, 1), Math.Sqrt(residual / (pairs.Count - 2) / xx), pairs.Count, start!.Value.ToString("yyyy-MM-dd"), finish!.Value.ToString("yyyy-MM-dd"));
    }
}
