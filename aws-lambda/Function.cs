using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]
namespace Exposure.Lambda;

/// <summary>API Gateway HTTP API payload v2 / Lambda Function URL handler.</summary>
public sealed class Function
{
    private readonly Func<Task<object>> getSnapshot;
    public Function() : this(MarketDataService.GetSnapshot) { }
    public Function(Func<Task<object>> getSnapshot) => this.getSnapshot = getSnapshot;

    public async Task<APIGatewayHttpApiV2ProxyResponse> FunctionHandler(
        APIGatewayHttpApiV2ProxyRequest request, ILambdaContext context)
    {
        var path = request.RawPath;
        if (path is not ("/api/market" or "/market"))
            return Json(404, new { error = "Not found." });
        if (!string.Equals(request.RequestContext?.Http?.Method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            var response = Json(405, new { error = "Use GET." });
            response.Headers["Allow"] = "GET";
            return response;
        }
        try
        {
            var response = Json(200, await getSnapshot());
            response.Headers["Cache-Control"] = "public, max-age=3600";
            return response;
        }
        catch (Exception)
        {
            context?.Logger.LogLine("Market snapshot failed.");
            return Json(503, new { error = "Market data temporarily unavailable." });
        }
    }

    private static APIGatewayHttpApiV2ProxyResponse Json(int status, object payload) => new()
    {
        StatusCode = status,
        Body = JsonSerializer.Serialize(payload),
        IsBase64Encoded = false,
        Headers = new Dictionary<string, string> {
            ["Content-Type"] = "application/json; charset=utf-8",
            ["Cache-Control"] = "no-store",
            ["X-Content-Type-Options"] = "nosniff"
        }
    };
}
