using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

public class MarketPostFunction
{
    [Function("MarketPost")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "market")] HttpRequestData req)
    {
        var snapshot = await MarketDataService.GetSnapshot();
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(snapshot);
        response.Headers.Add("Cache-Control", "no-store");
        return response;
    }
}
