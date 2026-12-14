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
