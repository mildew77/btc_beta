# BTC Lens · AWS Lambda backend

.NET 10 class-library Lambda handler for **API Gateway HTTP APIs (payload format 2.0)** or **Lambda Function URLs**. Returns the same JSON as the Azure `/api/market` endpoint, so the Vue converter can use either backend.

Supported requests: `GET /api/market` and `GET /market`. Other paths return 404 and other methods return 405. Provider failures remain explicit per security; unexpected failures return a generic, uncached 503.

## Build and test

From the repository root, with the .NET 10 SDK:

```sh
dotnet build aws-lambda/Exposure.Lambda.csproj
dotnet run --project aws-lambda/tests/Exposure.Lambda.Tests.csproj
```

These checks do not require AWS credentials, Azure Functions Core Tools, or a cloud deployment. The tests inject a snapshot rather than calling Yahoo.

## Package

Install AWS's .NET Lambda tooling once:

```sh
dotnet tool install --global Amazon.Lambda.Tools
```

Then package from this folder:

```sh
cd aws-lambda
dotnet lambda package --output-package /tmp/btc-lens-lambda.zip
```

Keep the sibling `api/` folder when building. The project links `api/MarketDataService.cs` and `api/Analytics.cs` at compile time to reuse the provider, catalog, cache and calculations. The packaged function has **no Azure Functions dependency** and does not need the source tree at runtime. Azure's `MarketFunction` now delegates to that same service, preserving its existing endpoint and snapshot exporter.

## Configure AWS Lambda

Create or update a function using the ZIP, or use your existing infrastructure pipeline. Settings are also recorded in `aws-lambda-tools-defaults.json`:

| Setting | Value |
| --- | --- |
| Runtime | `dotnet10` |
| Architecture | `x86_64` |
| Handler | `Exposure.Lambda::Exposure.Lambda.Function::FunctionHandler` |
| Memory | 256 MB |
| Timeout | 25 seconds |

Use your intended AWS region and a Lambda execution role. The application itself needs no AWS service permissions or API keys. It needs outbound HTTPS to Yahoo; keep it outside a private VPC unless you have configured outbound access. Logging, if enabled, requires the appropriate CloudWatch permissions.

For API Gateway, connect an **HTTP API** route `GET /api/market` to the Lambda with payload format **2.0**, and grant API Gateway permission to invoke it. REST API payload v1 is not supported by this handler. Alternatively, configure a Function URL and request its `/api/market` path. Use the authentication appropriate for your deployment; no public endpoint is created by these files.

After deployment, an AWS CLI smoke test can use the included sample event:

```sh
aws lambda invoke --function-name <your-function-name> --payload fileb://events/market.json /tmp/btc-lens-response.json
```

This invokes the deployed function and calls real market data; the sample event file alone does not create an HTTP endpoint.

## Connect Vue

Build Vue with the endpoint URL:

```sh
cd ../web
VITE_MARKET_URL=https://<your-api-host>/api/market npm run build
```

For local development with that remote endpoint, use the same environment variable with `npm run dev`. If the frontend and API have different origins, configure CORS on **API Gateway or the Function URL** for the exact frontend origin, `GET`, and any required preflight headers. No wildcard CORS is added by the handler. IAM-authenticated endpoints require a signing/authentication integration; the current Vue `fetch` does not sign AWS requests. A same-origin reverse proxy can preserve the existing `/api/market` frontend configuration.

## Data and cost behavior

The shared service uses the approved keyless Yahoo feed. Preferred regression windows use provider dividend-adjusted closes by default; `priceWindows` supplies their price-only comparison and `returnBasis` identifies the default basis. BTC and common shares remain price-only. Missing preferred adjusted history does not fall back to price returns. It has a fixed symbol allowlist, a one-hour cache **per warm execution environment**, and an in-process single-flight lock. Cold starts and concurrent environments each have their own cache. Cache response headers are not an API Gateway cache and do not prevent Lambda invocation charges. STRE still has no verified automatic feed mapping; missing data is explicit.

This optional live backend does not replace the default Azure static-snapshot deployment. Lambda, API Gateway, logs and related services can have usage charges; this folder provides no account-wide hard spending cap. No AWS resources have been deployed or modified.

References: [AWS .NET runtimes](https://docs.aws.amazon.com/lambda/latest/dg/lambda-csharp.html), [C# handler configuration](https://docs.aws.amazon.com/lambda/latest/dg/csharp-handler.html).
