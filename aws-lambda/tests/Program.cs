using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using Exposure;
using Exposure.Lambda;

void Check(bool success, string message) { if (!success) throw new Exception(message); }
var calls = 0;
var function = new Function(() => {
    calls++;
    return Task.FromResult<object>(new { fetchedAt = "2026-12-14", securities = new[] { new { symbol = "MSTR", windows = new { beta = new Fit(2, .8, .1, 60, "start", "end") } } } });
});
APIGatewayHttpApiV2ProxyRequest Request(string method, string path) => new() {
    RawPath = path,
    RequestContext = new() { Http = new() { Method = method } }
};
var response = await function.FunctionHandler(Request("GET", "/api/market"), null!);
Check(response.StatusCode == 200 && !response.IsBase64Encoded, "HTTP success envelope");
Check(response.Headers["Cache-Control"].Contains("3600"), "Success cache header");
using (var json = JsonDocument.Parse(response.Body))
    Check(json.RootElement.GetProperty("securities")[0].GetProperty("windows").GetProperty("beta").GetProperty("beta").GetDouble() == 2, "Frontend JSON casing");
Check((await function.FunctionHandler(Request("GET", "/market"), null!)).StatusCode == 200, "Function URL route");
Check((await function.FunctionHandler(Request("POST", "/api/market"), null!)).StatusCode == 405, "Reject mutations");
Check((await function.FunctionHandler(Request("GET", "/missing"), null!)).StatusCode == 404, "Reject unknown routes");
Check(calls == 2, "Rejected requests must not fetch prices");
var failing = new Function(() => throw new InvalidOperationException("private details"));
response = await failing.FunctionHandler(Request("GET", "/api/market"), null!);
Check(response.StatusCode == 503 && !response.Body.Contains("private details") && response.Headers["Cache-Control"] == "no-store", "Sanitize uncached errors");
Console.WriteLine("Passed Lambda HTTP contract, routes, JSON casing, cache headers, rejected methods and sanitized failures.");
