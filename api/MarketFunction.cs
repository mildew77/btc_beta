using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

public class MarketFunction
{
    public static readonly Security[] Catalog = MarketDataService.Catalog;
    public static Task<object> GetSnapshot() => MarketDataService.GetSnapshot();

    [Function("Market")]
    public async Task<HttpResponseData> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "market")] HttpRequestData req)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(await GetSnapshot());
        response.Headers.Add("Cache-Control", "public, max-age=3600");
        return response;
    }
}
