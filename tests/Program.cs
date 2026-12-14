using Exposure;
void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
var start = new DateOnly(2026, 1, 1);
var btc = new List<Price>(); var asset = new List<Price>();
double b = 100, a = 50; double lastEquityBtc = b;
for (int i=0; i<120; i++)
{
    var date = start.AddDays(i); b *= 1 + .015 * Math.Sin(i * .7);
    btc.Add(new(date,b));
    if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
    if (asset.Count > 0) a *= 1 + 2 * (b / lastEquityBtc - 1);
    asset.Add(new(date,a)); lastEquityBtc = b;
}
var fit = Analytics.Regress(asset,btc,90)!;
Check(fit is not null,"Expected fit");
Check(Math.Abs(fit!.Beta-2)<1e-9,"Beta must pair Friday-to-Monday on both assets");
Check(Math.Abs(fit.RSquared-1)<1e-9,"Perfect relationship R squared");
Check(fit.StandardError<1e-8,"Perfect relationship standard error");
Check(Analytics.Regress(asset.Take(10).ToArray(),btc,90) is null,"Reject short history");
Check(Analytics.Regress(asset,btc.Select(p=>p with{Close=100}).ToArray(),90) is null,"Reject zero benchmark variance");
Check(Analytics.Regress([],btc,90) is null,"Handle missing listing");
using (var json = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(fit)))
{
    Check(json.RootElement.GetProperty("beta").GetDouble() == fit.Beta, "Frontend JSON contract must use camelCase");
    Check(json.RootElement.GetProperty("rSquared").GetDouble() == fit.RSquared, "R squared JSON contract");
}
Console.WriteLine("Passed: paired weekends, known beta, R², standard error, short history, zero variance, unavailable listing.");

// Construct a known 2x BTC relationship with discrete dividend-related price drops.
var preferred = new List<Price>();
double quoted = 100, totalIndex = 100;
for (int i = 0; i < btc.Count; i++)
{
    if (i > 0)
    {
        var returnBtc = btc[i].Close / btc[i - 1].Close - 1;
        quoted = quoted * (1 + 2 * returnBtc) - (returnBtc > .005 ? 1 : 0);
        totalIndex *= 1 + 2 * returnBtc;
    }
    preferred.Add(new(btc[i].Date, quoted, totalIndex));
}
var totalFit = Analytics.Regress(preferred, btc, 90, includeDividends: true)!;
var priceFit = Analytics.Regress(preferred, btc, 90)!;
Check(Math.Abs(totalFit.Beta - 2) < 1e-9, "Adjusted returns recover the known dividend-inclusive beta");
Check(Math.Abs(priceFit.Beta - totalFit.Beta) > .01, "Price-only comparison retains ex-dividend drops");
var scaled = preferred.Select(p => p with { AdjustedClose = p.AdjustedClose * .7 }).ToArray();
Check(Math.Abs(Analytics.Regress(scaled, btc, 90, true)!.Beta - 2) < 1e-9, "Provider normalization must not change adjusted-return ratios");
var incomplete = preferred.Select((p, i) => i == preferred.Count - 10 ? p with { AdjustedClose = null } : p).ToArray();
Check(Analytics.Regress(incomplete, btc, 90, true) is null, "Missing adjusted data must never fall back to price returns");
Check(Analytics.Regress(incomplete, btc, 90) is not null, "Price-only comparison works without adjusted data");
var income = new List<Price>(); double incomeIndex = 100;
for (int i = 0; i < btc.Count; i++)
{
    if (i > 0) incomeIndex *= 1 + 2 * (btc[i].Close / btc[i - 1].Close - 1) + .001;
    income.Add(new(btc[i].Date, 100, incomeIndex));
}
Check(Math.Abs(Analytics.Regress(income, btc, 90, true)!.Beta - 2) < 1e-9, "Constant daily income belongs to the intercept, not added beta");

// Verify adjusted and quoted prices stay separate, with current-day bars excluded.
var security = MarketDataService.Catalog.Single(s => s.Symbol == "STRF");
var fixture = """
{"meta":{"exchangeTimezoneName":"America/New_York"},"timestamp":[1767294000,1767380400,1767466800],"indicators":{"quote":[{"close":[100,99,101]}],"adjclose":[{"adjclose":[98,99,101]}]}}
""";
using (var json = System.Text.Json.JsonDocument.Parse(fixture))
{
    var parsed = MarketDataService.ParseHistory(security, json.RootElement, new DateTimeOffset(2026,1,3,23,0,0,TimeSpan.Zero));
    Check(parsed.Prices.Length == 2, "Exclude the current exchange calendar day");
    Check(parsed.Prices[0].Close == 100 && parsed.Prices[0].AdjustedClose == 98, "Keep quote and regression inputs separate");
    Check(parsed.Error is null, "Complete adjusted history");
}
var missingFixture = fixture.Replace(",\"adjclose\":[{\"adjclose\":[98,99,101]}]", "");
using (var json = System.Text.Json.JsonDocument.Parse(missingFixture))
{
    var parsed = MarketDataService.ParseHistory(security, json.RootElement, DateTimeOffset.Parse("2026-01-05T00:00:00Z"));
    Check(parsed.Error?.Contains("Dividend-adjusted") == true, "Report provider omission explicitly");
    Check(parsed.Prices.All(p => p.AdjustedClose is null), "Never fabricate adjusted closes");
}
Console.WriteLine("Passed preferred dividend adjustment, price comparison, missing adjusted history, scale invariance, constant-income intercept and provider parsing.");

var dividendWeekdays = asset.Select((p,i) => new Price(p.Date, 100 - i * .1, p.Close)).ToArray();
Check(Math.Abs(Analytics.Regress(dividendWeekdays,btc,90,true)!.Beta - 2) < 1e-9, "Adjusted returns retain weekend interval alignment");
var oldMissing = preferred.Select((p,i) => i == 0 ? p with { AdjustedClose = null } : p).ToArray();
Check(Analytics.Regress(oldMissing,btc,30,true) is not null, "Missing older history does not invalidate an unaffected recent window");
var zeroAdjusted = preferred.Select((p,i) => i == preferred.Count-2 ? p with { AdjustedClose = 0 } : p).ToArray();
Check(Analytics.Regress(zeroAdjusted,btc,90,true) is null, "Reject invalid adjusted prices");
Console.WriteLine("Passed adjusted weekend alignment, unaffected recent windows and invalid adjusted prices.");
